namespace RcsPunjabCoperateSociety.Models.Workflow;

public static class WorkflowStatusCodes
{
    public const string Draft = "DRAFT";
    public const string SubmittedNew = "SUBMITTED_NEW";
    public const string SubmittedResubmit = "SUBMITTED_RESUBMIT";
    public const string PendingAccountVerify = "PENDING_ACCOUNT_VERIFY";
    public const string PendingDrReview = "PENDING_DR_REVIEW";
    public const string PendingArReview = "PENDING_AR_REVIEW";
    public const string PendingInspectorVerify = "PENDING_INSPECTOR_VERIFY";
    public const string PendingArApproval = "PENDING_AR_APPROVAL";
    public const string PendingDrApproval = "PENDING_DR_APPROVAL";
    public const string ApprovedPendingSigning = "APPROVED_PENDING_SIGNING";
    public const string Approved = "APPROVED";
    public const string ReturnedApplicant = "RETURNED_APPLICANT";
    public const string Rejected = "REJECTED";

    // --- NEW: AMENDMENT STATUSES ---
    public const string AmendStart = "WF_START";
    public const string AmendDraft = "AMEND_DRAFT";
    public const string AmendSubmitted = "AMEND_SUBMITTED";
    public const string AmendArPending = "AMEND_AR_PENDING";
    public const string AmendReturnedSociety = "AMEND_RETURNED_SOCIETY";
    public const string AmendApproved = "AMEND_APPROVED";
    public const string AmendRejected = "AMEND_REJECTED";

    // --- NEW: AUDIT CALENDAR STATUSES ---
    public const string AuditCalendarDraft = "AC_DRAFT";
    public const string AuditCalendarSubmitted = "AC_SUBMITTED";
    public const string AuditPendingSrAuditor = "AC_PENDING_SR_AUDITOR";
    public const string AuditReturnedToInspector = "AC_RETURNED_TO_INSPECTOR";
    public const string AuditPendingAuditOfficer = "AC_PENDING_AUDIT_OFFICER";
    public const string AuditApproved = "AC_APPROVED";
    public const string AuditRejected = "AC_REJECTED";

    // --- NEW: AUDIT REPORT STATUSES ---
    public const string AuditReportDraft = "AR_DRAFT";
    public const string AuditReportSubmitted = "AR_SUBMITTED";
    public const string AuditReportPendingSrAuditor = "AR_PENDING_SR_AUDITOR";
    public const string AuditReportReturnedToInspector = "AR_RETURNED_TO_INSPECTOR";
    public const string AuditReportPendingWithAR = "AR_PENDING_WITH_AR";
    public const string AuditReportCompleted = "AR_COMPLETED";
    public const string AuditReportRejected = "AR_REJECTED";


    // --- NEW: AMENDMENT STATUSES ---
    // public const string AmendArPending = "AMEND_AR_PENDING";
    // public const string AmendReturnedSociety = "AMEND_RETURNED_SOCIETY";
    // public const string AmendApproved = "AMEND_APPROVED";
    // public const string AmendRejected = "AMEND_REJECTED";

    // --- ANNUAL RETURN STATUSES ---
    public const string AnnualReturnDraft = "ANR_DRAFT";
    public const string AnnualReturnFiled = "FILED";
    public const string AnnualReturnPendingAudit = "PENDING_AUDIT";
    public const string AnnualReturnReturnedCorrection = "RETURNED_FOR_CORRECTION";
    public const string AnnualReturnPendingApproval = "PENDING_APPROVAL";
    public const string AnnualReturnReturnedReExam = "RETURNED_FOR_RE_EXAMINATION";
    public const string AnnualReturnAccepted = "ACCEPTED";
}


public static class WorkflowActorRoles
{
    public const string Applicant = "APPLICANT";
    public const string Society_user = "SOCIETY_USER";
    public const string DealingHand = "DEALING_HAND";
    public const string AccountOfficer = "ACCOUNT_OFFICER";
    public const string DeputyRegistrar = "DEPUTY_REGISTRAR";
    public const string AssistantRegistrar = "ASSISTANT_REGISTRAR";
    public const string Inspector = "INSPECTOR";
    public const string JointRegistrar = "JOINT_REGISTRAR";
    public const string AuditInspector = "AUDIT_INSPECTOR";
    public const string SrAuditor = "SR_AUDITOR";
    public const string AuditOfficer = "AUDIT_OFFICER";
}

public static class WorkflowActionKeys
{
    public const string ForwardAccount = "FORWARD_ACCOUNT";
    public const string ForwardDr = "FORWARD_DR";
    public const string ForwardAr = "FORWARD_AR";
    public const string AssignInspector = "ASSIGN_INSPECTOR";
    public const string InspectorSubmit = "INSPECTOR_SUBMIT";
    public const string ForwardArApproval = "FORWARD_AR_APPROVAL";
    public const string DrFinalApproval = "DR_FINAL_APPROVAL";
    public const string ArDigitalSignature = "AR_DIGITAL_SIGNATURE";
    public const string JointReject = "JOINT_REJECT";
    public const string ReturnApplicant = "RETURN_APPLICANT";
    public const string ReturnPrevious = "RETURN_PREVIOUS";
    public const string Resubmit = "RESUBMIT";

    // --- NEW: AMENDMENT ACTIONS ---
    public const string AmendSubmit = "AMEND_SUBMIT";
    public const string AmendResubmit = "AMEND_RESUBMIT";
    public const string AmendReturn = "AMEND_RETURN";
    public const string AmendApprove = "AMEND_APPROVE";
    public const string AmendReject = "AMEND_REJECT";

    // --- NEW: AUDIT CALENDAR ACTIONS ---
    public const string AuditSubmit = "AC_SUBMIT";
    public const string AuditResubmit = "AC_RESUBMIT";
    public const string AuditReturn = "AC_RETURN";
    public const string AuditForwardToAO = "AC_FORWARD_AO";
    public const string AuditApprove = "AC_APPROVED";
    public const string AuditReject = "AC_REJECTED";

    // --- NEW: AUDIT REPORT STATUSES ---
    public const string AuditReportSubmit = "AR_SUBMIT";
    public const string AuditReportResubmit = "AR_RESUBMIT";
    public const string AuditReportReturn = "AR_RETURN";
    public const string AuditReportForwardToAR = "AR_FORWARD_TO_AR";
    public const string AuditReportComplete = "AR_COMPLETED";
    public const string AuditReportReject = "AR_REJECTED";

    // --- NEW: AMENDMENT ACTIONS ---
    // public const string AmendSubmit = "AMEND_SUBMIT";
    // public const string AmendResubmit = "AMEND_RESUBMIT";
    // public const string AmendReturn = "AMEND_RETURN";
    // public const string AmendApprove = "AMEND_APPROVE";
    // public const string AmendReject = "AMEND_REJECT";

    // --- ANNUAL RETURN ACTIONS ---
    public const string AnnualReturnSubmit = "ANR_SUBMIT";
    public const string AnnualReturnResubmit = "ANR_RESUBMIT";
    public const string AnnualReturnForwardAr = "ANR_FORWARD_AR";
    public const string AnnualReturnReturnToSociety = "ANR_RETURN_SOCIETY";
    public const string AnnualReturnApprove = "ANR_APPROVE";
    public const string AnnualReturnReturnToDh = "ANR_RETURN_DH";
}

// public static class WorkflowModuleCodes
// {
//     public const string AnnualReturn = "ANNUAL_RETURN";
//     public const string SocietyAmendment = "SOCIETY_AMENDMENT";
//     public const string ApplicationRegistration = "APPLICATION REGISTRATION";
//     public const string AuditCalendar = "AUDIT_CALENDAR";
// }
