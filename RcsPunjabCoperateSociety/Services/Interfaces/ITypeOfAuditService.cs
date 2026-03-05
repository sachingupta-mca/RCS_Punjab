using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface ITypeOfAuditService
{
    Task<IReadOnlyCollection<TypeOfAuditDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<TypeOfAuditDto> CreateAsync(TypeOfAuditCreateRequestDto request, CancellationToken cancellationToken);
}
