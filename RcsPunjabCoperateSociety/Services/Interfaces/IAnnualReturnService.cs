using RcsPunjabCoperateSociety.DTOs.AnnualReturn;
using RcsPunjabCoperateSociety.DTOs.AnnualReturn.Responses;

namespace RcsPunjabCoperateSociety.Services.AnnualReturn
{
    public interface IAnnualReturnService
    {
        Task<Guid> SaveAndExecuteAsync(
            SaveAnnualReturnRequestDto dto,
            Guid userId,
            Guid societyId);

        Task<AnnualReturnResponseDto> GetByIdAsync(Guid annualReturnId);

        Task<IEnumerable<AnnualReturnResponseDto>> GetBySocietyAsync(Guid societyId);

        Task<IEnumerable<AnnualReturnDocumentResponseDto>> GetDocumentsAsync(Guid annualReturnId);

        Task<IEnumerable<SubmittedAnnualReturnListDto>> GetAllSubmittedAsync();

        // Task ExecuteWorkflowActionAsync(
        //     Guid annualReturnId,
        //     string actionCode,
        //     Guid userId,
        //     string? remarks);

        Task<(byte[]? Bytes, string ContentType, string FileName)> GetDocumentBytesAsync(Guid annualReturnId, string documentType);
    }
}
