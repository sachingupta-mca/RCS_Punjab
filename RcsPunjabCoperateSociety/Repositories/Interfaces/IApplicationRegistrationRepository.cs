using RcsPunjabCoperateSociety.Models;
using System.Data;

namespace RcsPunjabCoperateSociety.Repositories.Interfaces;

public interface IApplicationRegistrationRepository
{
    Task<ApplicationRegistration> UpsertSocietyContactDetailsAsync(SocietyContactDetails contactDetails, Guid applicantUserId, Guid createdByUserId, CancellationToken cancellationToken);
    Task<ApplicationRegistration> UpsertMembersAsync(Guid applicationId, Guid updatedByUserId, IEnumerable<MemberDetail> members, string? memberCsvFileUrl, CancellationToken cancellationToken);
    Task<ApplicationRegistration> UpsertDocumentsAndFeesAsync(Guid applicationId, Guid updatedByUserId, IEnumerable<DocumentUploadDetail> documents, FeeDetail feeDetail, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<DocumentRequirementStatus>> GetDocumentRequirementsAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<DocumentUploadDetail?> GetDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken);
    Task<DocumentUploadDetail> UpsertDocumentAsync(DocumentUploadDetail document, CancellationToken cancellationToken);
    Task<bool> DeleteDocumentAsync(Guid applicationId, Guid documentId, CancellationToken cancellationToken);
    Task<ApplicationRegistration> SubmitApplicationAsync(Guid applicationId, Guid submittedByUserId, string? remarks, CancellationToken cancellationToken);
    Task UpdateApplicationStatusAsync(Guid applicationId, string status, string assignedRole, int registrationStatusId, Guid actorUserId, IDbTransaction transaction);
    Task<ApplicationRegistration?> GetAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ApplicationRegistration>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken);
    Task<(IReadOnlyCollection<ApplicationRegistration> Items, int TotalCount)> GetByApplicantPagedAsync(
        Guid applicantUserId,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid applicationId, CancellationToken cancellationToken);
    Task<Guid> CreateSocietyFromApplicationAsync(Guid applicationId, DateTime registrationDate, string certificateNumber, string? certificatePath, DateTime? certificateIssuedOn, Guid issuedByUserId, CancellationToken cancellationToken);
    Task<int> GetDocumentTypeIdAsync(string documentTypeName, CancellationToken cancellationToken);
}
