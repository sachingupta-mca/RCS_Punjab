using RcsPunjabCoperateSociety.Models.SocietyAmendment;

namespace RcsPunjabCoperateSociety.Repositories.SocietyAmendment
{
    public interface ISocietyAmendmentHistoryRepository
    {
        Task InsertAsync(SocietyAmendmentHistory history);
    }
}
