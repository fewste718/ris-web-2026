using backend.Dtos;
using backend.Models;

namespace backend.Stores;

public interface ISupportTicketStore
{
    Task<UserRole?> GetUserRole(int userId, CancellationToken cancellationToken);
    Task<bool> EquipmentExists(int equipmentId, CancellationToken cancellationToken);
    Task<long> NextTicketNumber(CancellationToken cancellationToken);
    Task<IReadOnlyList<SupportTicketResponse>> List(int? assigneeUserId, SupportTicketStatus? status, CancellationToken cancellationToken);
    Task<SupportTicketResponse?> Get(int id, CancellationToken cancellationToken);
    Task<SupportTicketResponse> Add(SupportTicket ticket, CancellationToken cancellationToken);

    // Проверка состояния и изменение выполняются атомарно. null означает, что записи нет.
    Task<SupportTicketResponse?> Update(int id, Func<SupportTicket, CancellationToken, Task> change, CancellationToken cancellationToken);
}
