using AutoMapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services;

public class ApplicationRegistrationService : IApplicationRegistrationService
{
    private readonly IApplicationRegistrationRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<ApplicationRegistrationService> _logger;

    public ApplicationRegistrationService(
        IApplicationRegistrationRepository repository,
        IMapper mapper,
        ILogger<ApplicationRegistrationService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveSocietyContactDetailsAsync(SocietyContactDetailsRequestDto request, CancellationToken cancellationToken)
    {
        var contactDetails = _mapper.Map<SocietyContactDetails>(request);
        var application = await _repository.UpsertSocietyContactDetailsAsync(contactDetails, request.ApplicantUserId, request.CreatedByUserId, cancellationToken);
        _logger.LogInformation("Society contact details saved for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveMembersAsync(MembersUpsertRequestDto request, CancellationToken cancellationToken)
    {
        var memberModels = request.Members.Select(memberDto =>
        {
            var model = _mapper.Map<MemberDetail>(memberDto);
            model.MemberId = memberDto.MemberId ?? Guid.Empty;
            model.ApplicationId = request.ApplicationId;
            model.CreatedBy = request.UpdatedByUserId;
            model.CreatedOn = DateTime.UtcNow;
            return model;
        }).ToList();

        var application = await _repository.UpsertMembersAsync(request.ApplicationId, request.UpdatedByUserId, memberModels, request.MemberCsvFileUrl, cancellationToken);
        _logger.LogInformation("Members upserted for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto> SaveDocumentsAndFeesAsync(DocumentsAndFeeRequestDto request, CancellationToken cancellationToken)
    {
        var documentModels = request.Documents.Select(docDto =>
        {
            var model = _mapper.Map<DocumentUploadDetail>(docDto);
            model.DocumentId = docDto.DocumentId ?? Guid.Empty;
            model.ApplicationId = request.ApplicationId;
            model.UploadedBy = request.UpdatedByUserId;
            model.UploadedOn = DateTime.UtcNow;
            return model;
        }).ToList();

        var feeDetail = _mapper.Map<FeeDetail>(request.FeeDetail);
        feeDetail.ApplicationId = request.ApplicationId;
        feeDetail.CalculatedBy = request.UpdatedByUserId;
        feeDetail.CalculatedOn = DateTime.UtcNow;

        var application = await _repository.UpsertDocumentsAndFeesAsync(request.ApplicationId, request.UpdatedByUserId, documentModels, feeDetail, cancellationToken);
        _logger.LogInformation("Documents and fees saved for application {ApplicationId}", application.ApplicationId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto> SubmitApplicationAsync(ApplicationSubmissionRequestDto request, CancellationToken cancellationToken)
    {
        var application = await _repository.SubmitApplicationAsync(request.ApplicationId, request.SubmittedByUserId, request.Remarks, cancellationToken);
        _logger.LogInformation("Application {ApplicationId} submitted by {UserId}", application.ApplicationId, request.SubmittedByUserId);
        return _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<ApplicationRegistrationSummaryDto?> GetByIdAsync(Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await _repository.GetAsync(applicationId, cancellationToken);
        return application is null ? null : _mapper.Map<ApplicationRegistrationSummaryDto>(application);
    }

    public async Task<IReadOnlyCollection<ApplicationRegistrationSummaryDto>> GetByApplicantAsync(Guid applicantUserId, CancellationToken cancellationToken)
    {
        var applications = await _repository.GetByApplicantAsync(applicantUserId, cancellationToken);
        return applications.Select(_mapper.Map<ApplicationRegistrationSummaryDto>).ToList();
    }

}
