using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Requests;
using RcsPunjabCoperateSociety.DTOs.SocietyAmendment.Responses;

namespace RcsPunjabCoperateSociety.Services.SocietyAmendment
{
    public interface ISocietyAmendmentService
    {
        Task<Guid> SaveAndExecuteAsync(
            SaveDraftAmendmentRequestDto dto,
            Guid userId,
            Guid societyId);

        Task<AmendmentDetailResponseDto> GetByIdAsync(Guid amendmentId);

        Task<IEnumerable<AmendmentDetailResponseDto>> GetBySocietyAsync(Guid societyId);

        Task<IEnumerable<AmendmentDocumentResponseDto>> GetDocumentsAsync(Guid amendmentId);

        Task<IEnumerable<SubmittedAmendmentListDto>> GetAllSubmittedAsync();

        Task ExecuteWorkflowActionAsync(
            Guid amendmentId,
            string actionCode,
            Guid userId,
            string? remarks);

        Task<(byte[]? Bytes, string ContentType, string FileName)> GetDocumentBytesAsync(Guid amendmentId, string documentType);
    }
}
