using backend.Data;
using backend.Dtos;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public sealed class ReferenceDataService(AppDbContext db) : IReferenceDataService
{
    public async Task<IReadOnlyList<EquipmentResponse>> GetEquipment(CancellationToken cancellationToken) =>
        await (
            from item in db.Equipment.AsNoTracking()
            join client in db.Clients.AsNoTracking() on item.ClientId equals client.Id
            orderby item.Id
            select new EquipmentResponse(item.Id, item.Name, client.Id, client.Name))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<EngineerResponse>> GetEngineers(IReadOnlyList<string?>? roles, CancellationToken cancellationToken)
    {
        if (roles is not null && (roles.Count != 1 || roles[0] != nameof(UserRole.Engineer)))
            throw new SupportTicketException(400, "Допустим только один фильтр role=Engineer.");

        return await db.Users.AsNoTracking()
            .Where(user => user.Role == UserRole.Engineer)
            .OrderBy(user => user.Id)
            .Select(user => new EngineerResponse(user.Id, user.FullName))
            .ToArrayAsync(cancellationToken);
    }
}
