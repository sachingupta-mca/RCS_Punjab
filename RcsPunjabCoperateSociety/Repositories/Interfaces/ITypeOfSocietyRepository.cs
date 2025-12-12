using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface ITypeOfSocietyRepository
{
    Task<IReadOnlyCollection<TypeOfSociety>> GetAllAsync(CancellationToken cancellationToken);
    Task<TypeOfSociety?> GetByIdAsync(int typeId, CancellationToken cancellationToken);
    Task<TypeOfSociety> CreateAsync(TypeOfSociety typeOfSociety, CancellationToken cancellationToken);
    Task<TypeOfSociety?> UpdateAsync(TypeOfSociety typeOfSociety, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int typeId, CancellationToken cancellationToken);
}
