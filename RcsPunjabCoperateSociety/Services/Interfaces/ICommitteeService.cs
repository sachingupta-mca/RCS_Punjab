using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface ICommitteeService
    {
        Task ConstituteCommitteeAsync(long societyId, long reportId);
    }
}
