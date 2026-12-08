using backend.Dtos;
using backend.Models;
using backend.Stores;

namespace backend.Services;

public sealed class SupportTicketService(ISupportTicketStore store) : ISupportTicketService
{
    public async Task<IReadOnlyList<SupportTicketResponse>> GetAll(int userId, string? status, CancellationToken cancellationToken)
    {
        var role = await GetRole(userId, cancellationToken);
        SupportTicketStatus? filter = status is null ? null : ParseStatus(status);
        return await store.List(role == UserRole.Engineer ? userId : null, filter, cancellationToken);
    }

    public async Task<SupportTicketResponse> GetById(int id, int userId, CancellationToken cancellationToken)
    {
        var role = await GetRole(userId, cancellationToken);
        var item = await store.Get(id, cancellationToken) ?? throw TicketNotFound();
        EnsureVisible(role, userId, item.AssigneeUserId);
        return item;
    }

    public async Task<SupportTicketResponse> Create(CreateSupportTicketRequest request, int userId, CancellationToken cancellationToken)
    {
        EnsureDispatcher(await GetRole(userId, cancellationToken));
        if (!await store.EquipmentExists(request.EquipmentId, cancellationToken))
            throw new SupportTicketException(400, "Оборудование или организация-клиент не найдены.");

        var serial = await store.NextTicketNumber(cancellationToken);
        var createdAt = DateTimeOffset.UtcNow;
        return await store.Add(new SupportTicket
        {
            Number = $"SUP-{createdAt.Year}-{serial:D4}",
            Title = request.Title!, Description = request.Description!,
            EquipmentId = request.EquipmentId, CreatedByUserId = userId, CreatedAt = createdAt
        }, cancellationToken);
    }

    public async Task<SupportTicketResponse> Assign(int id, AssignSupportTicketRequest request, int userId, CancellationToken cancellationToken)
    {
        EnsureDispatcher(await GetRole(userId, cancellationToken));
        return await store.Update(id, async (item, ct) =>
        {
            if (item.Status != SupportTicketStatus.New)
                throw new SupportTicketException(409, "Назначение разрешено только для новой заявки.");
            if (await store.GetUserRole(request.AssigneeUserId, ct) != UserRole.Engineer)
                throw new SupportTicketException(400, "Укажите существующего инженера.");
            item.AssigneeUserId = request.AssigneeUserId;
        }, cancellationToken) ?? throw TicketNotFound();
    }

    public async Task<SupportTicketResponse> ChangeStatus(int id, ChangeSupportTicketStatusRequest request, int userId, CancellationToken cancellationToken)
    {
        var role = await GetRole(userId, cancellationToken);
        var target = ParseStatus(request.Status!);
        var allowed = role switch
        {
            UserRole.Dispatcher => target == SupportTicketStatus.Cancelled,
            UserRole.Engineer => target is SupportTicketStatus.InProgress or SupportTicketStatus.Closed,
            _ => false
        };
        if (!allowed)
            throw new SupportTicketException(403, "Действие недоступно вашей роли.");

        return await store.Update(id, (item, _) =>
        {
            EnsureVisible(role, userId, item.AssigneeUserId);
            var allowedTransition = (item.Status, target) switch
            {
                (SupportTicketStatus.New or SupportTicketStatus.InProgress, SupportTicketStatus.Cancelled) => true,
                (SupportTicketStatus.New, SupportTicketStatus.InProgress) => true,
                (SupportTicketStatus.InProgress, SupportTicketStatus.Closed) => true,
                _ => false
            };
            if (!allowedTransition)
                throw new SupportTicketException(409, "Переход недопустим для текущего статуса заявки.");
            item.Status = target;
            return Task.CompletedTask;
        }, cancellationToken) ?? throw TicketNotFound();
    }

    private async Task<UserRole> GetRole(int id, CancellationToken cancellationToken) =>
        await store.GetUserRole(id, cancellationToken)
        ?? throw new SupportTicketException(401, "Войдите в систему.");

    private static SupportTicketException TicketNotFound() => new(404, "Заявка не найдена.");

    private static void EnsureVisible(UserRole role, int userId, int? assigneeUserId)
    {
        if (role == UserRole.Engineer && assigneeUserId != userId)
            throw new SupportTicketException(403, "Заявка не назначена этому инженеру.");
    }

    private static void EnsureDispatcher(UserRole role)
    {
        if (role != UserRole.Dispatcher)
            throw new SupportTicketException(403, "Действие доступно только диспетчеру.");
    }

    private static SupportTicketStatus ParseStatus(string value)
    {
        if (Enum.TryParse<SupportTicketStatus>(value, out var status) && Enum.GetName(status) == value)
            return status;
        throw new SupportTicketException(400, "Допустимы New, InProgress, Closed, Cancelled.");
    }
}
