using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Enums;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class DisputeCaseService : IDisputeCaseService
    {
        private readonly IDisputeCaseRepository _repository;
        private readonly IDisputeFeeRepository _feeRepository;
        private readonly IDisputeDocumentRepository _documentRepository;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DisputeCaseService> _logger;

        public DisputeCaseService(
            IDisputeCaseRepository repository,
            IDisputeFeeRepository feeRepository,
            IDisputeDocumentRepository documentRepository,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<DisputeCaseService> logger)
        {
            _repository = repository;
            _feeRepository = feeRepository;
            _documentRepository = documentRepository;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<DisputeCaseSummaryDto> SaveCaseDetailsAsync(DisputeCaseDetailsDto request, CancellationToken cancellationToken)
        {
            DisputeCase disputeCase;
            if (request.CaseId.HasValue && request.CaseId.Value != Guid.Empty)
            {
                disputeCase = await _repository.GetDisputeCaseAsync(request.CaseId.Value, cancellationToken);
                if (disputeCase == null) throw new KeyNotFoundException($"Dispute Case {request.CaseId} not found.");
                
                disputeCase.CourtLevel = request.CourtLevel.ToString();
                disputeCase.DisputeCategory = request.DisputeCategory.ToString();
                disputeCase.DisputeType = request.DisputeType.ToString();
                disputeCase.UpdatedBy = request.CreatedByUserId ?? Guid.Empty;
            }
            else
            {
                disputeCase = new DisputeCase
                {
                    CaseId = Guid.NewGuid(),
                    CourtLevel = request.CourtLevel.ToString(),
                    DisputeCategory = request.DisputeCategory.ToString(),
                    DisputeType = request.DisputeType.ToString(),
                    Status = "DRAFT",
                    CreatedBy = request.CreatedByUserId ?? Guid.Empty,
                    UpdatedBy = request.CreatedByUserId ?? Guid.Empty,
                    CreatedOn = DateTime.UtcNow,
                    PetitionerDetails = "{}",
                    RespondentDetails = "{}"
                };
            }

            var savedCase = await _repository.UpsertDisputeCaseAsync(disputeCase, request.CreatedByUserId ?? Guid.Empty, cancellationToken);
            return MapToSummary(savedCase);
        }

        public async Task<DisputeCaseSummaryDto> SavePartyDetailsAsync(DisputeCasePartyDetailsDto request, CancellationToken cancellationToken)
        {
            var existingCase = await _repository.GetDisputeCaseAsync(request.CaseId, cancellationToken);
            if (existingCase == null) throw new KeyNotFoundException($"Dispute Case {request.CaseId} not found.");

            existingCase.PetitionerDetails = JsonSerializer.Serialize(request.PetitionerDetails);
            existingCase.RespondentDetails = JsonSerializer.Serialize(request.RespondentDetails);
            existingCase.UpdatedBy = request.UpdatedByUserId;

            var savedCase = await _repository.UpsertDisputeCaseAsync(existingCase, request.UpdatedByUserId, cancellationToken);
            return MapToSummary(savedCase);
        }

        public async Task<DisputeCaseSummaryDto> SaveParticularsAsync(DisputeCaseParticularsDto request, CancellationToken cancellationToken)
        {
            var existingCase = await _repository.GetDisputeCaseAsync(request.CaseId, cancellationToken);
            if (existingCase == null) throw new KeyNotFoundException($"Dispute Case {request.CaseId} not found.");

            existingCase.Subject = request.Subject;
            existingCase.DescriptionOfDispute = request.DescriptionOfDispute;
            existingCase.CauseOfAction = request.CauseOfAction;
            existingCase.ReliefClaimed = request.ReliefClaimed;
            existingCase.ListOfDocumentsReliedUpon = request.ListOfDocumentsReliedUpon;
            existingCase.UpdatedBy = request.UpdatedByUserId;

            var savedCase = await _repository.UpsertDisputeCaseAsync(existingCase, request.UpdatedByUserId, cancellationToken);
            return MapToSummary(savedCase);
        }

        public async Task<DisputeCaseSummaryDto> SubmitCaseAsync(DisputeCaseSubmissionDto request, CancellationToken cancellationToken)
        {
            var existingCase = await _repository.GetDisputeCaseAsync(request.CaseId, cancellationToken);
            if (existingCase == null) throw new KeyNotFoundException($"Dispute Case {request.CaseId} not found.");

            if (!request.IsVerified) throw new InvalidOperationException("Case must be verified before submission.");

            existingCase.IsVerified = true;
            existingCase.Status = "PENDING_FEE_PAYMENT"; 
            existingCase.UpdatedBy = request.SubmittedByUserId;

            var savedCase = await _repository.UpsertDisputeCaseAsync(existingCase, request.SubmittedByUserId, cancellationToken);
            return MapToSummary(savedCase);
        }

        public async Task<bool> DeleteCaseAsync(Guid caseId, Guid userId, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"Attempting to delete case {caseId} by user {userId}");
            
            var existingCase = await _repository.GetDisputeCaseAsync(caseId, cancellationToken);
            if (existingCase == null) 
            {
                _logger.LogWarning($"Delete failed: Case {caseId} not found.");
                throw new KeyNotFoundException($"Dispute Case {caseId} not found.");
            }

            _logger.LogInformation($"Case loaded. Status: {existingCase.Status}, CreatedBy: {existingCase.CreatedBy}");

            if (existingCase.CreatedBy != userId) 
            {
                 _logger.LogWarning($"Delete failed: Authorization mismatch. Case Owner: {existingCase.CreatedBy}, Requestor: {userId}");
                 throw new UnauthorizedAccessException("You are not authorized to delete this case.");
            }

            if (existingCase.Status != "DRAFT") 
            {
                _logger.LogWarning($"Delete failed: Status is {existingCase.Status}, expected DRAFT.");
                throw new InvalidOperationException("Only DRAFT cases can be deleted.");
            }

            // Soft delete by updating status
            var result = await _repository.UpdateStatusAsync(caseId, "DELETED", cancellationToken);
            _logger.LogInformation($"Delete Status Update Result: {result}");
            return result;
        }

        private static DisputeCaseSummaryDto MapToSummary(DisputeCase savedCase)
        {
            return new DisputeCaseSummaryDto
            {
                CaseId = savedCase.CaseId,
                CaseNumber = savedCase.CaseNumber ?? "PENDING",
                Status = savedCase.Status,
                CourtLevel = savedCase.CourtLevel,
                Subject = savedCase.Subject,
                CreatedOn = savedCase.CreatedOn
            };
        }



        public async Task<object> InitiatePaymentAsync(Guid caseId, Guid userId, string returnUrl, CancellationToken cancellationToken)
        {
            var disputeCase = await _repository.GetDisputeCaseAsync(caseId, cancellationToken);
            if (disputeCase == null) throw new KeyNotFoundException("Case not found");

            decimal feeAmount = 500.00m; // This could be dynamic based on dispute type
            string orderId = $"DIS-{caseId}-{DateTime.UtcNow.Ticks}";

            // 1. Log Intention in our system
            var disputeFee = new DisputeFee
            {
                FeeId = Guid.NewGuid(),
                CaseId = caseId,
                CalculatedAmount = feeAmount,
                TransactionId = null, // Will get from Gateway
                PaymentStatus = "PENDING",
                PaymentDate = null,
                CreatedBy = userId
            };
            await _feeRepository.CreateAsync(disputeFee, cancellationToken);

            // 2. Call Payment Gateway Service
            var client = _httpClientFactory.CreateClient("PaymentGateway");
            var requestDto = new PaymentInitiateRequestDto
            {
                UserId = userId,
                Amount = feeAmount,
                OrderId = orderId,
                Gateway = PaymentGateway.SBIEpay, 
                PaymentMethod = "NetBanking",
                SocietyID = 0 // Dispute fee might not be tied to a society ID in the same way, using 0 for now
            };

            var response = await client.PostAsJsonAsync("api/Payments/CreatePayment", requestDto, cancellationToken);
            response.EnsureSuccessStatusCode();

            var paymentResponse = await response.Content.ReadFromJsonAsync<PaymentInitiateResponseDto>(cancellationToken: cancellationToken);

            // 3. Update our record with Gateway Transaction ID if needed (optional since we have OrderId)
             if (paymentResponse != null)
             {
                 disputeFee.TransactionId = paymentResponse.TransactionId; // This is the Gateway's transaction ID
                 // Update if we want to store it immediately, but status is still PENDING
             }

            return new 
            {
                CaseId = caseId,
                Amount = feeAmount,
                FeeType = "DISPUTE_FILING",
                UserId = userId,
                RedirectUrl = paymentResponse?.RedirectUrl,
                TransactionId = paymentResponse?.TransactionId
            };
        }

        public async Task<bool> VerifyPaymentAsync(Guid caseId, object paymentData, CancellationToken cancellationToken)
        {
            bool isSuccess = false;
            string? transactionId = null;

            // paymentData is the payload coming back from the Gateway call or redirect
            // We need to verify it with the Payment Gateway Service
            
            var client = _httpClientFactory.CreateClient("PaymentGateway");
            
            // Assume gateway is SBIEpay for now
            var response = await client.PostAsJsonAsync("api/Payments/verify/SBIEpay", paymentData, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var verificationResult = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
                if (verificationResult.TryGetProperty("success", out var successProp) && successProp.GetBoolean())
                {
                    isSuccess = true;
                }
            }

            if (isSuccess)
            {
                // We need to find which Fee record this corresponds to. 
                // Ideally, the paymentData contains our OrderId or TransactionId.
                // For this implementation, we might need to rely on the latest PENDING fee for this case 
                // OR extract ID from paymentData if possible.
                // Let's assume we update the latest PENDING fee for the case.
                
                var fee = await _feeRepository.GetByCaseIdAsync(caseId, cancellationToken);
                if (fee != null && fee.PaymentStatus != "SUCCESS")
                {
                    fee.PaymentStatus = "SUCCESS";
                    fee.PaymentDate = DateTime.UtcNow;
                    // Extract transaction ID from payload if possible, or leave as is
                    await _feeRepository.UpdateAsync(fee, cancellationToken);
                }

                await _repository.UpdateStatusAsync(caseId, "FILED", cancellationToken);
                
                _logger.LogInformation($"Payment confirmed for Case {caseId}. Status updated to FILED.");
            }
            else
            {
                 // Create failed fee record or update existing
                 var fee = await _feeRepository.GetByCaseIdAsync(caseId, cancellationToken);
                 if (fee != null && fee.PaymentStatus == "PENDING")
                 {
                     fee.PaymentStatus = "FAILED";
                     await _feeRepository.UpdateAsync(fee, cancellationToken);
                 }
            }
            
            return isSuccess;
        }

        public async Task<IReadOnlyCollection<DisputeCaseSummaryDto>> GetMyDisputesAsync(Guid userId, CancellationToken cancellationToken)
        {
            var cases = await _repository.GetByApplicantAsync(userId, cancellationToken);
            return cases.Select(c => new DisputeCaseSummaryDto
            {
                CaseId = c.CaseId,
                CaseNumber = c.CaseNumber ?? "PENDING",
                Status = c.Status,
                CourtLevel = c.CourtLevel,
                Subject = c.Subject,
                CreatedOn = c.CreatedOn
            }).ToList();
        }

        public async Task<DisputeDocument> UploadDocumentAsync(Guid caseId, Microsoft.AspNetCore.Http.IFormFile file, int? documentTypeId, Guid userId, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("File is empty");

            var disputeCase = await _repository.GetDisputeCaseAsync(caseId, cancellationToken);
            if (disputeCase == null) throw new KeyNotFoundException("Dispute case not found");

            // Define storage path
            var uploadsRoot = _configuration["FileStorage:DocumentsRoot"] ?? "App_Data/uploads";
            var caseFolder = Path.Combine(Directory.GetCurrentDirectory(), uploadsRoot, "disputes", caseId.ToString());
            
            if (!Directory.Exists(caseFolder))
            {
                Directory.CreateDirectory(caseFolder);
            }

            // Create unique filename
            var originalFileName = file.FileName;
            var fileExtension = Path.GetExtension(originalFileName);
            var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(caseFolder, uniqueFileName);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            // Save metadata
            var document = new DisputeDocument
            {
                DocumentId = Guid.NewGuid(),
                CaseId = caseId,
                DocumentTypeId = documentTypeId,
                OriginalFileName = originalFileName,
                StoragePath = Path.Combine(uploadsRoot, "disputes", caseId.ToString(), uniqueFileName), // Use relative path or stored path
                FileSizeBytes = file.Length,
                UploadedOn = DateTime.UtcNow,
                UploadedBy = userId
            };

            return await _documentRepository.CreateAsync(document, cancellationToken);
        }

        public async Task<IEnumerable<DisputeDocument>> GetDocumentsAsync(Guid caseId, CancellationToken cancellationToken)
        {
            return await _documentRepository.GetByCaseIdAsync(caseId, cancellationToken);
        }
    }
}
