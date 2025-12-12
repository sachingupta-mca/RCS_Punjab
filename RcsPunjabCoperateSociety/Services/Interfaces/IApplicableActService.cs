using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface IApplicableActService
{
    Task<IReadOnlyCollection<ApplicableActDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ApplicableActDto?> GetByIdAsync(int actId, CancellationToken cancellationToken);
    Task<ApplicableActDto> CreateAsync(ApplicableActCreateRequestDto request, CancellationToken cancellationToken);
    Task<ApplicableActDto?> UpdateAsync(int actId, ApplicableActUpdateRequestDto request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int actId, CancellationToken cancellationToken);
}
