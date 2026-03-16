using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace RcsPunjabCoperateSociety.DTOs;

public class WorkflowCaseSummaryDto
{
    public Guid CaseId { get; set; }
    public string Module { get; set; } = "REGISTRATION";
    public string SocietyName { get; set; } = string.Empty;
    public string ProposedSocietyName { get; set; } = string.Empty;
    public string TypeOfSociety { get; set; } = string.Empty;
    public DateTime SubmittedOn { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public string ForwardedBy { get; set; } = string.Empty;
    public string AssignedRole { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
}

public class WorkflowMemberSnapshotDto
{
    public int TotalMembers { get; set; }
    public decimal TotalShareCapital { get; set; }
}

public class WorkflowDocumentDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime UploadedOn { get; set; }
    public string UploadedBy { get; set; } = string.Empty;
    public string? DownloadUrl { get; set; }
}

public class WorkflowHistoryEventDto
{
    public string Id { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string ActionBy { get; set; } = string.Empty;
    public string ActionRole { get; set; } = string.Empty;
    public DateTime ActionOn { get; set; }
    public string? Remarks { get; set; }
}

public class WorkflowChecklistItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public string? Remarks { get; set; }
}

public class WorkflowNoteDto
{
    public string Id { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }
    public string Visibility { get; set; } = "internal";
    public string Message { get; set; } = string.Empty;
}

public class WorkflowNoteRequestDto
{
    [Required]
    public string Message { get; set; } = string.Empty;

    public string Visibility { get; set; } = "internal";
}

public class WorkflowCaseDetailDto : WorkflowCaseSummaryDto
{
    public string AreaOfOperations { get; set; } = string.Empty;
    public string ApplicantName { get; set; } = string.Empty;
    public string? ApplicantMobile { get; set; }
    public string? ApplicantEmail { get; set; }
    public string? ContactAddress { get; set; }
    public decimal FeeAmount { get; set; }
    public bool FeeVerified { get; set; }
    public WorkflowMemberSnapshotDto MemberSnapshot { get; set; } = new();
    public List<WorkflowDocumentDto> Documents { get; set; } = new();
    public List<WorkflowHistoryEventDto> Timeline { get; set; } = new();
    public List<WorkflowChecklistItemDto> Checklist { get; set; } = new();
    public List<WorkflowNoteDto> Notes { get; set; } = new();
}

public class WorkflowActionRequestDto
{
    [Required]
    public string Action { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public Dictionary<string, object>? Payload { get; set; }
}

public class WorkflowActionResponseDto
{
    public required WorkflowCaseDetailDto Case { get; init; }
    public string StatusMessage { get; init; } = string.Empty;
}

public class WorkflowActionConfigDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public List<string> FromStatuses { get; set; } = new();
    public List<Guid> PermissionIds { get; set; } = new();
    public bool RemarksRequired { get; set; }
    public bool RequiresChecklist { get; set; }
}

public class WorkflowChecklistUpdateRequestDto
{
    [Required]
    public string Status { get; set; } = "pending";

    public string? Remarks { get; set; }
}

public class WorkflowForwardFileRequestDto
{
    [Required]
    public string ForwardTo { get; set; } = string.Empty;

    public string? Remarks { get; set; }

    [Required]
    public string FileName { get; set; } = string.Empty;

    public string MimeType { get; set; } = "application/octet-stream";

    [Required]
    public string FileContentBase64 { get; set; } = string.Empty;
}

public class WorkflowForwardFileResponseDto
{
    public string ReferenceId { get; set; } = string.Empty;
    public Guid CaseId { get; set; }
    public string ForwardTo { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string StoredFileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public DateTime UploadedOn { get; set; }
}

public class WorkflowFieldReportRequestDto
{
    [Required]
    public string FileName { get; set; } = string.Empty;

    public string MimeType { get; set; } = "application/pdf";

    [Required]
    public string FileContentBase64 { get; set; } = string.Empty;
}

public class WorkflowFieldReportResponseDto
{
    public Guid DocumentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public DateTime UploadedOn { get; set; }
}
