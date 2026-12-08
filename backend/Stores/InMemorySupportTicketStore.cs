using backend.Data;
using backend.Dtos;
using backend.Models;

namespace backend.Stores;

// Для сценариев сервиса с начальными учебными справочниками и без PostgreSQL.
public sealed class InMemorySupportTicketStore : ISupportTicketStore, IDisposable
{
    private readonly Dictionary<int, SupportTicket> _tickets = [];
    private readonly SemaphoreSlim _gate = new(1);
    private int _nextId;
    private long _lastNumber;

    public Task<UserRole?> GetUserRole(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(ReferenceData.Users.SingleOrDefault(user => user.Id == userId)?.Role);

    public Task<bool> EquipmentExists(int equipmentId, CancellationToken cancellationToken) =>
        Task.FromResult(ReferenceData.Equipment.Any(item => item.Id == equipmentId));

    public Task<long> NextTicketNumber(CancellationToken cancellationToken) =>
        Task.FromResult(Interlocked.Increment(ref _lastNumber));

    public async Task<IReadOnlyList<SupportTicketResponse>> List(int? assigneeUserId, SupportTicketStatus? status, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return _tickets.Values
                .Where(ticket => assigneeUserId is null || ticket.AssigneeUserId == assigneeUserId)
                .Where(ticket => status is null || ticket.Status == status)
                .OrderBy(ticket => ticket.Id).Select(ToResponse).ToArray();
        }
        finally { _gate.Release(); }
    }

    public async Task<SupportTicketResponse?> Get(int id, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return _tickets.TryGetValue(id, out var ticket) ? ToResponse(ticket) : null; }
        finally { _gate.Release(); }
    }

    public async Task<SupportTicketResponse> Add(SupportTicket ticket, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var saved = Copy(ticket);
            saved.Id = ++_nextId;
            var response = ToResponse(saved);
            _tickets.Add(saved.Id, saved);
            return response;
        }
        finally { _gate.Release(); }
    }

    public async Task<SupportTicketResponse?> Update(int id, Func<SupportTicket, CancellationToken, Task> change, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!_tickets.TryGetValue(id, out var ticket))
                return null;

            var edited = Copy(ticket);
            await change(edited, cancellationToken);
            var response = ToResponse(edited);
            _tickets[id] = edited;
            return response;
        }
        finally { _gate.Release(); }
    }

    public void Dispose() => _gate.Dispose();

    private static SupportTicket Copy(SupportTicket ticket) => new()
    {
        Id = ticket.Id, Number = ticket.Number, Title = ticket.Title, Description = ticket.Description,
        EquipmentId = ticket.EquipmentId, CreatedByUserId = ticket.CreatedByUserId, CreatedAt = ticket.CreatedAt,
        Status = ticket.Status, AssigneeUserId = ticket.AssigneeUserId
    };

    private static SupportTicketResponse ToResponse(SupportTicket ticket)
    {
        var equipment = ReferenceData.Equipment.Single(item => item.Id == ticket.EquipmentId);
        var client = ReferenceData.Clients.Single(item => item.Id == equipment.ClientId);
        var assignee = ReferenceData.Users.SingleOrDefault(user => user.Id == ticket.AssigneeUserId);
        return new SupportTicketResponse(ticket.Id, ticket.Number, ticket.Title, ticket.EquipmentId,
            equipment.Name, client.Id, client.Name, ticket.Description, ticket.Status.ToString(),
            ticket.CreatedByUserId, ticket.AssigneeUserId, assignee?.FullName, ticket.CreatedAt);
    }
}
