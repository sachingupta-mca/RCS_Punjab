using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.DTOs.AnnualReturn;

// TYPE ALIAS (MANDATORY)
using AnnualReturnModel =
    RcsPunjabCoperateSociety.Models.AnnualReturn.AnnualReturn;

namespace RcsPunjabCoperateSociety.Repositories.AnnualReturn
{
    public interface IAnnualReturnRepository
    {
        

        Task<Guid> InsertAnnualReturnAsync(AnnualReturnModel annualReturn);

        Task UpdateAnnualReturnAsync(
            AnnualReturnModel annualReturn,
            Guid userId);

        Task UpdateStatusAsync(
            Guid annualReturnId,
            string status,
            bool isLocked,
            Guid userId,
            DateTime? submittedAt,
            IDbTransaction tx);

        Task<AnnualReturnModel?> GetAnnualReturnByIdAsync(Guid annualReturnId);

        Task<AnnualReturnModel?> GetLatestAnnualReturnBySocietyAsync(Guid societyId);

        Task<IEnumerable<AnnualReturnModel>> GetAnnualReturnBySocietyIdAsync(Guid societyId);

        Task<IEnumerable<AnnualReturnModel>> GetAllSubmittedAsync();

        Task<Guid> GetSocietyIDByUserID(SaveAnnualReturnRequestDto dto);


    }
}
