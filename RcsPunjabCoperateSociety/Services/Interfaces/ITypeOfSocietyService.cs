using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces;

public interface ITypeOfSocietyService
{
    Task<IReadOnlyCollection<TypeOfSocietyDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<TypeOfSocietyDto?> GetByIdAsync(int typeId, CancellationToken cancellationToken);
    Task<TypeOfSocietyDto> CreateAsync(TypeOfSocietyCreateRequestDto request, CancellationToken cancellationToken);
    Task<TypeOfSocietyDto?> UpdateAsync(int typeId, TypeOfSocietyUpdateRequestDto request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int typeId, CancellationToken cancellationToken);
}
