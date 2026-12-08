using backend.Data;
using backend.Dtos;
using backend.Models;
using backend.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Stores;

public sealed class EfSupportTicketStore(AppDbContext db) : ISupportTicketStore
{
    public Task<UserRole?> GetUserRole(int userId, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Where(user => user.Id == userId)
            .Select(user => (UserRole?)user.Role).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> EquipmentExists(int equipmentId, CancellationToken cancellationToken) =>
        db.Equipment.AnyAsync(equipment => equipment.Id == equipmentId, cancellationToken);

    public Task<long> NextTicketNumber(CancellationToken cancellationToken) =>
        db.Database.SqlQueryRaw<long>("SELECT nextval('support_ticket_number_seq') AS \"Value\"")
            .SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<SupportTicketResponse>> List(int? assigneeUserId, SupportTicketStatus? status, CancellationToken cancellationToken)
    {
        var tickets = db.SupportTickets.AsNoTracking();
        if (assigneeUserId is not null)
            tickets = tickets.Where(item => item.AssigneeUserId == assigneeUserId);
        if (status is not null)
            tickets = tickets.Where(item => item.Status == status);

        return await Responses(tickets.OrderBy(item => item.Id)).ToArrayAsync(cancellationToken);
    }

    public Task<SupportTicketResponse?> Get(int id, CancellationToken cancellationToken) =>
        Responses(db.SupportTickets.AsNoTracking().Where(item => item.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<SupportTicketResponse> Add(SupportTicket ticket, CancellationToken cancellationToken)
    {
        db.SupportTickets.Add(ticket);
        await Save(cancellationToken);
        return await GetSavedResponse(ticket.Id, cancellationToken);
    }

    public async Task<SupportTicketResponse?> Update(int id, Func<SupportTicket, CancellationToken, Task> change, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Блокировка не даёт двум PATCH одновременно проверить устаревший статус.
        var ticket = await db.SupportTickets.FromSqlInterpolated($"SELECT * FROM support_tickets WHERE id = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (ticket is null)
            return null;

        await change(ticket, cancellationToken);
        await Save(cancellationToken);
        var response = await GetSavedResponse(id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    private async Task Save(CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "support_tickets_number_key" })
        {
            throw new SupportTicketException(409, "Заявка с таким номером уже существует.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new SupportTicketException(400, "Оборудование или сотрудник не найдены.");
        }
    }

    private Task<SupportTicketResponse> GetSavedResponse(int id, CancellationToken cancellationToken) =>
        Responses(db.SupportTickets.AsNoTracking().Where(item => item.Id == id)).SingleAsync(cancellationToken);

    private IQueryable<SupportTicketResponse> Responses(IQueryable<SupportTicket> tickets) =>
        from ticket in tickets
        join equipment in db.Equipment on ticket.EquipmentId equals equipment.Id
        join client in db.Clients on equipment.ClientId equals client.Id
        join engineer in db.Users on ticket.AssigneeUserId equals (int?)engineer.Id into engineers
        from assignee in engineers.DefaultIfEmpty()
        select new SupportTicketResponse(ticket.Id, ticket.Number, ticket.Title, ticket.EquipmentId,
            equipment.Name, client.Id, client.Name, ticket.Description, ticket.Status.ToString(),
            ticket.CreatedByUserId, ticket.AssigneeUserId, assignee == null ? null : assignee.FullName, ticket.CreatedAt);
}
