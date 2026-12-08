using backend.Dtos;

namespace backend.Services;

public interface IReferenceDataService
{
    Task<IReadOnlyList<EquipmentResponse>> GetEquipment(CancellationToken cancellationToken);
    Task<IReadOnlyList<EngineerResponse>> GetEngineers(IReadOnlyList<string?>? roles, CancellationToken cancellationToken);
}
