using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public record WorkflowStatusDefinition(
    string Status,
    string DisplayName,
    string AssignedRole,
    string Description,
    string? BusinessStatus = null // Optional: Business-level status code (e.g., "APPROVED")
);

public sealed record WorkflowActionDefinition
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public required string ToStatus { get; init; }
    public required IReadOnlyCollection<string> FromStatuses { get; init; }
    public required IReadOnlyDictionary<string, string> ActorRoles { get; init; }
    public bool RemarksRequired { get; init; }
    public bool RequiresChecklist { get; init; }
    public string StatusMessage { get; init; } = string.Empty;

    public string GetActorRoleForStatus(string status)
    {
        if (ActorRoles.TryGetValue(status, out var role))
        {
            return role;
        }

        throw new InvalidOperationException($"Action {Key} is not available from {status}.");
    }
}

public static class WorkflowMasterDefinitions
{
    public static readonly IReadOnlyDictionary<string, WorkflowStatusDefinition> Statuses =
        new ReadOnlyDictionary<string, WorkflowStatusDefinition>(
            new Dictionary<string, WorkflowStatusDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                [WorkflowStatusCodes.SubmittedNew] = new(WorkflowStatusCodes.SubmittedNew, "Submitted (New)", WorkflowActorRoles.DealingHand, "New application available for dealing hand scrutiny."),
                [WorkflowStatusCodes.SubmittedResubmit] = new(WorkflowStatusCodes.SubmittedResubmit, "Submitted (Resubmission)", WorkflowActorRoles.DealingHand, "Application resubmitted after applicant corrections."),
                [WorkflowStatusCodes.PendingAccountVerify] = new(WorkflowStatusCodes.PendingAccountVerify, "Pending Account Verification", WorkflowActorRoles.AccountOfficer, "Account officer verifies payment details."),
                [WorkflowStatusCodes.PendingDrReview] = new(WorkflowStatusCodes.PendingDrReview, "Pending DR Review", WorkflowActorRoles.DeputyRegistrar, "Deputy Registrar reviews and assigns AR jurisdiction."),
                [WorkflowStatusCodes.PendingArReview] = new(WorkflowStatusCodes.PendingArReview, "Pending AR Review", WorkflowActorRoles.AssistantRegistrar, "Assistant Registrar reviews and assigns inspector."),
                [WorkflowStatusCodes.PendingInspectorVerify] = new(WorkflowStatusCodes.PendingInspectorVerify, "Pending Inspector Verification", WorkflowActorRoles.Inspector, "Inspector performs field verification."),
                [WorkflowStatusCodes.PendingArApproval] = new(WorkflowStatusCodes.PendingArApproval, "Pending AR Approval", WorkflowActorRoles.AssistantRegistrar, "Assistant Registrar checks inspector report."),
                [WorkflowStatusCodes.PendingDrApproval] = new(WorkflowStatusCodes.PendingDrApproval, "Pending DR Approval", WorkflowActorRoles.DeputyRegistrar, "Deputy Registrar final approval stage."),
                [WorkflowStatusCodes.ApprovedPendingSigning] = new(WorkflowStatusCodes.ApprovedPendingSigning, "Approved - Pending Signing", WorkflowActorRoles.AssistantRegistrar, "Awaiting Assistant Registrar digital signing."),
                [WorkflowStatusCodes.Approved] = new(WorkflowStatusCodes.Approved, "Approved", WorkflowActorRoles.AssistantRegistrar, "Approved by Assistant Registrar."),
                [WorkflowStatusCodes.ReturnedApplicant] = new(WorkflowStatusCodes.ReturnedApplicant, "Returned to Applicant", WorkflowActorRoles.Applicant, "Applicant must address objections and resubmit."),
                [WorkflowStatusCodes.Rejected] = new(WorkflowStatusCodes.Rejected, "Rejected", WorkflowActorRoles.AssistantRegistrar, "Application rejected by Assistant Registrar."),

                //Audit Calendar Statuses
                [WorkflowStatusCodes.AuditCalendarDraft] = new(WorkflowStatusCodes.AuditCalendarDraft,"Audit Calendar Draft",WorkflowActorRoles.AuditInspector, "Application is saved as DRAFT"),
                [WorkflowStatusCodes.AuditCalendarSubmitted] = new(WorkflowStatusCodes.AuditCalendarSubmitted,"Audit Calendar Submitted",WorkflowActorRoles.AuditInspector,"Application is Submitted"),
                [WorkflowStatusCodes.AuditPendingSrAuditor] = new(WorkflowStatusCodes.AuditPendingSrAuditor,"Audit Calendar sent to Sr. Auditor",WorkflowActorRoles.SrAuditor, "Sr. Auditor to review Audit Calendar"),
                [WorkflowStatusCodes.AuditReturnedToInspector] = new(WorkflowStatusCodes.AuditReturnedToInspector,"Audit Calendar Returned to Inspector",WorkflowActorRoles.Inspector,"Sr. Auditor returned Audit Calendar to Inspector"),
                [WorkflowStatusCodes.AuditPendingAuditOfficer] = new(WorkflowStatusCodes.AuditPendingAuditOfficer,"Audit Calendar sent to Audit Officer",WorkflowActorRoles.AuditOfficer, "Audit Officer takes the final call whether to accept or reject"),
                [WorkflowStatusCodes.AuditApproved] = new(WorkflowStatusCodes.AuditApproved,"Audit Calendar Approved",WorkflowActorRoles.AuditOfficer,"Audit Officer Approves"),
                [WorkflowStatusCodes.AuditRejected] = new(WorkflowStatusCodes.AuditRejected,"Audit Calendar Rejected",WorkflowActorRoles.AuditOfficer,"Audit Officer Rejected"),
    
                //Audit Report Statuses
                [WorkflowStatusCodes.AuditReportDraft] = new(WorkflowStatusCodes.AuditReportDraft,"Audit Report Draft",WorkflowActorRoles.AuditInspector, "Report is saved as DRAFT"),
                [WorkflowStatusCodes.AuditReportSubmitted] = new(WorkflowStatusCodes.AuditReportDraft,"Audit Report Submitted",WorkflowActorRoles.AuditInspector, "Report is Submitted"),
                [WorkflowStatusCodes.AuditReportPendingSrAuditor] = new(WorkflowStatusCodes.AuditReportPendingSrAuditor,"Audit Report sent to Sr. Auditor",WorkflowActorRoles.SrAuditor, "Sr. Auditor to review Audit Report"),
                [WorkflowStatusCodes.AuditReportReturnedToInspector] = new(WorkflowStatusCodes.AuditReportReturnedToInspector,"Audit Report returned to Inspector",WorkflowActorRoles.SrAuditor, "Sr. Auditor returned Audit Report to Inspector"),
                [WorkflowStatusCodes.AuditReportPendingWithAR] = new(WorkflowStatusCodes.AuditReportPendingWithAR,"Audit Report sent to Asst. Registrar",WorkflowActorRoles.AssistantRegistrar, "Asst. Registrar takes the final call whether to accept or reject"),
                [WorkflowStatusCodes.AuditReportCompleted] = new(WorkflowStatusCodes.AuditReportCompleted,"Audit Report Completed",WorkflowActorRoles.AssistantRegistrar,"Asst. Registrar Approves"),
                [WorkflowStatusCodes.AuditReportRejected] = new(WorkflowStatusCodes.AuditReportRejected,"Audit Report Rejected",WorkflowActorRoles.AssistantRegistrar,"Asst. Registrar Rejected"),                

                // AMENDMENT WORKFLOW STATUSES
                [WorkflowStatusCodes.AmendDraft] = new WorkflowStatusDefinition(WorkflowStatusCodes.AmendDraft, "Amendment Draft", WorkflowActorRoles.Society_user, "Draft amendment saved by society.", "DRAFT"),
                [WorkflowStatusCodes.AmendSubmitted] = new WorkflowStatusDefinition(WorkflowStatusCodes.AmendSubmitted, "Amendment Submitted", WorkflowActorRoles.Society_user, "Amendment Submitted by society.", "SUBMITTED"),
                [WorkflowStatusCodes.AmendArPending] = new WorkflowStatusDefinition(WorkflowStatusCodes.AmendArPending, "Pending with Assistant Registrar", WorkflowActorRoles.AssistantRegistrar, "Amendment pending with Assistant Registrar for scrutiny.", "SUBMITTED"),
                [WorkflowStatusCodes.AmendReturnedSociety] = new WorkflowStatusDefinition(WorkflowStatusCodes.AmendReturnedSociety, "Returned to Society", WorkflowActorRoles.Society_user, "Returned to society for correction.", "RETURNED"),
                [WorkflowStatusCodes.AmendApproved] = new WorkflowStatusDefinition(WorkflowStatusCodes.AmendApproved, "Approved", WorkflowActorRoles.AssistantRegistrar, "Amendment approved.", "APPROVED"),
                [WorkflowStatusCodes.AmendRejected] = new WorkflowStatusDefinition(WorkflowStatusCodes.AmendRejected, "Rejected", WorkflowActorRoles.AssistantRegistrar, "Amendment rejected.", "REJECTED"),

                [WorkflowStatusCodes.AnnualReturnDraft] = new(WorkflowStatusCodes.AnnualReturnDraft, "Draft", WorkflowActorRoles.Society_user, "Draft Annual Return"),
                [WorkflowStatusCodes.AnnualReturnFiled] = new(WorkflowStatusCodes.AnnualReturnFiled, "Filed", WorkflowActorRoles.DealingHand, "Filed by Society"),
                [WorkflowStatusCodes.AnnualReturnPendingAudit] = new(WorkflowStatusCodes.AnnualReturnPendingAudit, "Pending Audit", WorkflowActorRoles.DealingHand, "Undergoing Verification"),
                [WorkflowStatusCodes.AnnualReturnReturnedCorrection] = new(WorkflowStatusCodes.AnnualReturnReturnedCorrection, "Returned For Correction", WorkflowActorRoles.Society_user, "Returned to Society"),
                [WorkflowStatusCodes.AnnualReturnPendingApproval] = new(WorkflowStatusCodes.AnnualReturnPendingApproval, "Pending Approval", WorkflowActorRoles.AssistantRegistrar, "Pending AR Approval"),
                [WorkflowStatusCodes.AnnualReturnReturnedReExam] = new(WorkflowStatusCodes.AnnualReturnReturnedReExam, "Returned For Re-Examination", WorkflowActorRoles.DealingHand, "Returned to Dealing Hand"),
                [WorkflowStatusCodes.AnnualReturnAccepted] = new(WorkflowStatusCodes.AnnualReturnAccepted, "Accepted", WorkflowActorRoles.AssistantRegistrar, "Accepted"),
            });

    public static readonly IReadOnlyDictionary<string, WorkflowActionDefinition> Actions =
        new ReadOnlyDictionary<string, WorkflowActionDefinition>(
            new Dictionary<string, WorkflowActionDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                [WorkflowActionKeys.ForwardAccount] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ForwardAccount,
                    Label = "Forward to Accounts",
                    ToStatus = WorkflowStatusCodes.PendingAccountVerify,
                    FromStatuses = new[] { WorkflowStatusCodes.SubmittedNew, WorkflowStatusCodes.SubmittedResubmit },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.SubmittedNew] = WorkflowActorRoles.DealingHand,
                        [WorkflowStatusCodes.SubmittedResubmit] = WorkflowActorRoles.DealingHand
                    },
                    StatusMessage = "Forwarded to Account Officer for fee verification."
                },
                [WorkflowActionKeys.ReturnApplicant] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ReturnApplicant,
                    Label = "Return to Applicant",
                    ToStatus = WorkflowStatusCodes.ReturnedApplicant,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.SubmittedNew,
                        WorkflowStatusCodes.SubmittedResubmit,
                        WorkflowStatusCodes.PendingDrReview,
                        WorkflowStatusCodes.PendingArReview,
                        WorkflowStatusCodes.PendingArApproval,
                        WorkflowStatusCodes.PendingDrApproval
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.SubmittedNew] = WorkflowActorRoles.DealingHand,
                        [WorkflowStatusCodes.SubmittedResubmit] = WorkflowActorRoles.DealingHand,
                        [WorkflowStatusCodes.PendingDrReview] = WorkflowActorRoles.DeputyRegistrar,
                        [WorkflowStatusCodes.PendingArReview] = WorkflowActorRoles.AssistantRegistrar,
                        [WorkflowStatusCodes.PendingArApproval] = WorkflowActorRoles.AssistantRegistrar,
                        [WorkflowStatusCodes.PendingDrApproval] = WorkflowActorRoles.DeputyRegistrar
                    },
                    RemarksRequired = true,
                    StatusMessage = "Returned to applicant with objections."
                },
                [WorkflowActionKeys.ReturnPrevious] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ReturnPrevious,
                    Label = "Send Back",
                    ToStatus = WorkflowStatusCodes.PendingAccountVerify,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.PendingAccountVerify,
                        WorkflowStatusCodes.PendingDrReview,
                        WorkflowStatusCodes.PendingArReview,
                        WorkflowStatusCodes.PendingInspectorVerify,
                        WorkflowStatusCodes.PendingArApproval,
                        WorkflowStatusCodes.PendingDrApproval
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingAccountVerify] = WorkflowActorRoles.AccountOfficer,
                        [WorkflowStatusCodes.PendingDrReview] = WorkflowActorRoles.DeputyRegistrar,
                        [WorkflowStatusCodes.PendingArReview] = WorkflowActorRoles.AssistantRegistrar,
                        [WorkflowStatusCodes.PendingInspectorVerify] = WorkflowActorRoles.Inspector,
                        [WorkflowStatusCodes.PendingArApproval] = WorkflowActorRoles.AssistantRegistrar,
                        [WorkflowStatusCodes.PendingDrApproval] = WorkflowActorRoles.DeputyRegistrar
                    },
                    RemarksRequired = true,
                    StatusMessage = "Sent back to the previous officer for review."
                },
                [WorkflowActionKeys.Resubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.Resubmit,
                    Label = "Applicant Resubmission",
                    ToStatus = WorkflowStatusCodes.SubmittedResubmit,
                    FromStatuses = new[] { WorkflowStatusCodes.ReturnedApplicant },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.ReturnedApplicant] = WorkflowActorRoles.Applicant
                    },
                    StatusMessage = "Application resubmitted by applicant."
                },
                [WorkflowActionKeys.ForwardDr] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ForwardDr,
                    Label = "Forward to Deputy Registrar",
                    ToStatus = WorkflowStatusCodes.PendingDrReview,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingAccountVerify },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingAccountVerify] = WorkflowActorRoles.AccountOfficer
                    },
                    StatusMessage = "Forwarded to Deputy Registrar for review."
                },
                [WorkflowActionKeys.ForwardAr] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ForwardAr,
                    Label = "Forward to Assistant Registrar",
                    ToStatus = WorkflowStatusCodes.PendingArReview,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingDrReview },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingDrReview] = WorkflowActorRoles.DeputyRegistrar
                    },
                    StatusMessage = "Forwarded to Assistant Registrar."
                },
                [WorkflowActionKeys.AssignInspector] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AssignInspector,
                    Label = "Assign Inspector",
                    ToStatus = WorkflowStatusCodes.PendingInspectorVerify,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingArReview },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingArReview] = WorkflowActorRoles.AssistantRegistrar
                    },
                    StatusMessage = "Inspector assigned for field verification."
                },
                [WorkflowActionKeys.InspectorSubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.InspectorSubmit,
                    Label = "Submit Field Report",
                    ToStatus = WorkflowStatusCodes.PendingArApproval,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingInspectorVerify },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingInspectorVerify] = WorkflowActorRoles.Inspector
                    },
                    StatusMessage = "Inspector report submitted."
                },
                [WorkflowActionKeys.ForwardArApproval] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ForwardArApproval,
                    Label = "Forward for AR Approval",
                    ToStatus = WorkflowStatusCodes.PendingDrApproval,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingArApproval },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingArApproval] = WorkflowActorRoles.AssistantRegistrar
                    },
                    RequiresChecklist = true,
                    StatusMessage = "Forwarded to Deputy Registrar for final approval."
                },
                [WorkflowActionKeys.DrFinalApproval] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.DrFinalApproval,
                    Label = "Final Approval",
                    ToStatus = WorkflowStatusCodes.ApprovedPendingSigning,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingDrApproval },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingDrApproval] = WorkflowActorRoles.DeputyRegistrar
                    },
                    StatusMessage = "Final approval granted. Pending digital signing."
                },
                [WorkflowActionKeys.ArDigitalSignature] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ArDigitalSignature,
                    Label = "Final Approval",
                    ToStatus = WorkflowStatusCodes.Approved,
                    FromStatuses = new[] { WorkflowStatusCodes.ApprovedPendingSigning },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.ApprovedPendingSigning] = WorkflowActorRoles.AssistantRegistrar
                    },
                    StatusMessage = "Final approval granted. Pending digital signing."
                },
                [WorkflowActionKeys.JointReject] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.JointReject,
                    Label = "Reject Application",
                    ToStatus = WorkflowStatusCodes.Rejected,
                    FromStatuses = new[] { WorkflowStatusCodes.PendingDrApproval },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingDrApproval] = WorkflowActorRoles.DeputyRegistrar
                    },
                    RemarksRequired = true,
                    StatusMessage = "Application rejected."
                },

                // --- AUDIT CALENDAR ACTIONS ---

                [WorkflowActionKeys.AuditSubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditSubmit,
                    Label = "Audit Calendar Submission",
                    ToStatus = WorkflowStatusCodes.AuditPendingSrAuditor,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditCalendarSubmitted },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditCalendarSubmitted] = WorkflowActorRoles.AuditInspector
                    },
                    StatusMessage = "Audit Inspector Creates and Submits Audit Calendar Application"
                },

                [WorkflowActionKeys.AuditResubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditResubmit,
                    Label = "Audit Calendar Re-Submission",
                    ToStatus = WorkflowStatusCodes.AuditPendingSrAuditor,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReturnedToInspector },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReturnedToInspector] = WorkflowActorRoles.AuditInspector
                    },
                    StatusMessage = "Audit Inspector Re-Submits Returned Calendar"
                },

                [WorkflowActionKeys.AuditReturn] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReturn,
                    Label = "Audit Calendar Returned",
                    ToStatus = WorkflowStatusCodes.AuditReturnedToInspector,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditPendingSrAuditor },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditPendingSrAuditor] = WorkflowActorRoles.SrAuditor
                    },
                    RemarksRequired = true,
                    StatusMessage = "Sr. Auditor Returns the Audit Calendar to Audit Inspector"
                },

                [WorkflowActionKeys.AuditForwardToAO] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditForwardToAO,
                    Label = "Forward to Audit Officer",
                    ToStatus = WorkflowStatusCodes.AuditPendingAuditOfficer,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditPendingSrAuditor },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditPendingSrAuditor] = WorkflowActorRoles.SrAuditor
                    },
                    StatusMessage = "Sr. Auditor verifies and forward it to AO for approval"
                },

                [WorkflowActionKeys.AuditApprove] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditApprove,
                    Label = "Audit Officer Approves",
                    ToStatus = WorkflowStatusCodes.AuditApproved,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditPendingAuditOfficer },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditPendingAuditOfficer] = WorkflowActorRoles.AuditOfficer
                    },
                    RemarksRequired = true,
                    StatusMessage = "Audit Officer Verifies and Approves the Audit Calendar"
                },

                [WorkflowActionKeys.AuditReject] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReject,
                    Label = "Audit Officer Rejected",
                    ToStatus = WorkflowStatusCodes.AuditRejected,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditPendingAuditOfficer },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditPendingAuditOfficer] = WorkflowActorRoles.AuditOfficer
                    },
                    RemarksRequired = true,
                    StatusMessage = "Audit Officer Verifies and Reject the Audit Calendar"
                },

                // --- AMENDMENT ACTIONS ---
                [WorkflowActionKeys.AmendSubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AmendSubmit,
                    Label = "Submit Amendment",
                    ToStatus = WorkflowStatusCodes.AmendArPending,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.AmendDraft,
                        WorkflowStatusCodes.AmendReturnedSociety
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AmendDraft] = WorkflowActorRoles.Society_user,
                        [WorkflowStatusCodes.AmendReturnedSociety] = WorkflowActorRoles.Society_user
                    },
                    StatusMessage = "Amendment submitted and moved to Assistant Registrar."
                },

                // --- AMENDMENT ACTIONS ---  
                [WorkflowActionKeys.AmendSubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AmendSubmit,
                    Label = "Submit Amendment",
                    ToStatus = WorkflowStatusCodes.AmendArPending,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.Draft,
                        "AMEND_SUBMITTED"
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.Draft] = WorkflowActorRoles.Applicant,
                        ["AMEND_SUBMITTED"] = WorkflowActorRoles.Applicant
                    },
                    StatusMessage = "Amendment submitted and moved to Assistant Registrar."
                },

                // [WorkflowActionKeys.AmendResubmit] = new WorkflowActionDefinition
                // {
                //     Key = WorkflowActionKeys.AmendResubmit,
                //     Label = "Resubmit Amendment",
                //     ToStatus = WorkflowStatusCodes.AmendArPending,
                //     FromStatuses = new[]
                //     {
                //         WorkflowStatusCodes.AmendReturnedSociety
                //     },
                //     ActorRoles = new Dictionary<string, string>
                //     {
                //         [WorkflowStatusCodes.AmendReturnedSociety] = WorkflowActorRoles.Applicant
                //     },
                //     StatusMessage = "Amendment resubmitted after corrections."
                // },

                [WorkflowActionKeys.AmendResubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AmendResubmit,
                    Label = "Resubmit Amendment",
                    ToStatus = WorkflowStatusCodes.AmendArPending,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.AmendReturnedSociety
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AmendReturnedSociety] = WorkflowActorRoles.Society_user
                    },
                    StatusMessage = "Amendment resubmitted after corrections."
                },

                [WorkflowActionKeys.AmendReturn] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AmendReturn,
                    Label = "Return Amendment to Society",
                    ToStatus = WorkflowStatusCodes.AmendReturnedSociety,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.AmendArPending
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AmendArPending] = WorkflowActorRoles.AssistantRegistrar
                    },
                    RemarksRequired = true,
                    StatusMessage = "Amendment returned to society for correction."
                },

                [WorkflowActionKeys.AmendApprove] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AmendApprove,
                    Label = "Approve Amendment",
                    ToStatus = WorkflowStatusCodes.AmendApproved,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.AmendArPending
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AmendArPending] = WorkflowActorRoles.AssistantRegistrar
                    },
                    StatusMessage = "Amendment approved."
                },

                [WorkflowActionKeys.AmendReject] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AmendReject,
                    Label = "Reject Amendment",
                    ToStatus = WorkflowStatusCodes.AmendRejected,
                    FromStatuses = new[]
                    {
                        WorkflowStatusCodes.AmendArPending
                    },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AmendArPending] = WorkflowActorRoles.AssistantRegistrar
                    },
                    RemarksRequired = true,
                    StatusMessage = "Amendment rejected."
                },

                // --- AUDIT REPORT ACTIONS ---

                [WorkflowActionKeys.AuditReportSubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReportSubmit,
                    Label = "Audit Report Submission",
                    ToStatus = WorkflowStatusCodes.AuditReportPendingSrAuditor,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReportSubmitted },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReportSubmitted] = WorkflowActorRoles.AuditInspector
                    },
                    StatusMessage = "Audit Inspector Creates and Submits Audit Report"
                },

                [WorkflowActionKeys.AuditReportResubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReportResubmit,
                    Label = "Audit Report Re-Submission",
                    ToStatus = WorkflowStatusCodes.AuditReportPendingSrAuditor,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReportReturnedToInspector },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReportReturnedToInspector] = WorkflowActorRoles.AuditInspector
                    },
                    StatusMessage = "Audit Inspector Re-Submits Returned Audit Report"
                },

                [WorkflowActionKeys.AuditReportReturn] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReportReturn,
                    Label = "Audit Report Returned",
                    ToStatus = WorkflowStatusCodes.AuditReportReturnedToInspector,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReportPendingSrAuditor },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReportPendingSrAuditor] = WorkflowActorRoles.SrAuditor
                    },
                    StatusMessage = "Sr. Auditor Returns the Audit Report to Audit Inspector"
                },

                [WorkflowActionKeys.AuditReportForwardToAR] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReportForwardToAR,
                    Label = "Audit Report Forwarded to Asst. Registrar",
                    ToStatus = WorkflowStatusCodes.AuditReportPendingWithAR,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReportPendingSrAuditor },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReportPendingSrAuditor] = WorkflowActorRoles.SrAuditor
                    },
                    StatusMessage = "Sr. Auditor verifies the Audit Report and forwad it to Asst. Registrar"
                },

                [WorkflowActionKeys.AuditReportComplete] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReportComplete,
                    Label = "Audit Report Forwarded to Asst. Registrar",
                    ToStatus = WorkflowStatusCodes.AuditReportCompleted,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReportPendingWithAR },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReportPendingWithAR] = WorkflowActorRoles.AssistantRegistrar
                    },
                    StatusMessage = "Asst. Registrar verifies the Audit Report and approves"
                },

                [WorkflowActionKeys.AuditReportReject] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AuditReportReject,
                    Label = "Audit Report Forwarded to Asst. Registrar",
                    ToStatus = WorkflowStatusCodes.AuditReportRejected,
                    FromStatuses = new[] { WorkflowStatusCodes.AuditReportPendingWithAR },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AuditReportPendingWithAR] = WorkflowActorRoles.AssistantRegistrar
                    },
                    StatusMessage = "Asst. Registrat verifies the Audit Report and rejects"
                },
            });

    public static bool TryGetStatus(string status, out WorkflowStatusDefinition definition)
    {
        return Statuses.TryGetValue(status, out definition!);
    }

    public static WorkflowStatusDefinition GetStatus(string status)
    {
        if (TryGetStatus(status, out var definition))
        {
            return definition;
        }

        throw new InvalidOperationException($"Unknown workflow status: {status}");
    }
}
