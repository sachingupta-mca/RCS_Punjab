using RcsPunjabCoperateSociety.DTOs;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface ICommitteeService
    {
        Task<CommitteeResponseDto> GenerateCommittee(long societyId);
    }
}
