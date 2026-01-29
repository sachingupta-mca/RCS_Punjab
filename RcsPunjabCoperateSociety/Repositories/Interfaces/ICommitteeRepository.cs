using RcsPunjabCoperateSociety.Models;
using System.Net.Sockets;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces
{
    public interface ICommitteeRepository
    {
        Task<long> SaveAsync(Committee committee);
        Task<long> GetOfficerId(string designation, long jurisdictionId);
        Task<SocietyInfo> GetByIdAsync(Guid societyId);
    }
}
