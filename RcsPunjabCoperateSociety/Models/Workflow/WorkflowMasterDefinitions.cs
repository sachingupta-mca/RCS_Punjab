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

                [WorkflowStatusCodes.AuditCalendarDraft] = new(WorkflowStatusCodes.AuditCalendarDraft, "Audit Calendar Draft", WorkflowActorRoles.AuditInspector, "Application is saved as DRAFT"),
                [WorkflowStatusCodes.AuditCalendarSubmitted] = new(WorkflowStatusCodes.AuditCalendarSubmitted, "Audit Calendar Submitted", WorkflowActorRoles.AuditInspector, "Application is Submitted"),
                [WorkflowStatusCodes.AuditPendingSrAuditor] = new(WorkflowStatusCodes.AuditPendingSrAuditor, "Audit Calendar sent to Sr. Auditor", WorkflowActorRoles.SrAuditor, "Sr. Auditor to review Audit Calendar"),
                [WorkflowStatusCodes.AuditReturnedToInspector] = new(WorkflowStatusCodes.AuditReturnedToInspector, "Audit Calendar Returned to Inspector", WorkflowActorRoles.Inspector, "Sr. Auditor returned Audit Calendar to Inspector"),
                [WorkflowStatusCodes.AuditPendingAuditOfficer] = new(WorkflowStatusCodes.AuditPendingAuditOfficer, "Audit Calendar sent to Audit Officer", WorkflowActorRoles.AuditOfficer, "Audit Officer takes the final call whether to accept or reject"),
                [WorkflowStatusCodes.AuditApproved] = new(WorkflowStatusCodes.AuditApproved, "Audit Calendar Approved", WorkflowActorRoles.AuditOfficer, "Audit Officer Approves"),
                [WorkflowStatusCodes.AuditRejected] = new(WorkflowStatusCodes.AuditRejected, "Audit Calendar Rejected", WorkflowActorRoles.AuditOfficer, "Audit Officer Rejected"),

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
        // Assuming this status key is also intended to be a constant if it existed, but leaving as string literal if not in our new list or if it was omitted. 
        // Wait, "AMEND_SUBMITTED" was in the previous file content but I didn't see it in Statuses list. 
        // Investigating file content in step 40... lines 360-376.
        // It uses "AMEND_SUBMITTED". This status wasn't defined in lines 69-102 of the file view.
        // I will assume for now it stays as string or if I should map it. 
        // The user didn't ask to define AMEND_SUBMITTED status constant, only action keys and existing status keys. 
        // But "AMEND_SUBMITTED" looks like a legacy status.
        // I will check if "AMEND_SUBMITTED" is defined in WorkflowConstants.
        // Step 81 view showed no "AMEND_SUBMITTED".
        // I will keep "AMEND_SUBMITTED" string literal for now to avoid breaking unknown dependencies, 
        // OR replace DRAFT and keep AMEND_SUBMITTED checks.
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
                        [WorkflowStatusCodes.AmendReturnedSociety] = WorkflowActorRoles.Applicant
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

                [WorkflowActionKeys.AnnualReturnSubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AnnualReturnSubmit,
                    Label = "Submit Return",
                    ToStatus = WorkflowStatusCodes.AnnualReturnFiled,
                    FromStatuses = new[] { WorkflowStatusCodes.AnnualReturnDraft },
                    ActorRoles = new Dictionary<string, string> { [WorkflowStatusCodes.AnnualReturnDraft] = WorkflowActorRoles.Society_user },
                    StatusMessage = "Annual Return Submitted"
                },
                [WorkflowActionKeys.AnnualReturnResubmit] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AnnualReturnResubmit,
                    Label = "Resubmit Return",
                    ToStatus = WorkflowStatusCodes.AnnualReturnFiled,
                    FromStatuses = new[] { WorkflowStatusCodes.AnnualReturnReturnedCorrection },
                    ActorRoles = new Dictionary<string, string> { [WorkflowStatusCodes.AnnualReturnReturnedCorrection] = WorkflowActorRoles.Society_user },
                    StatusMessage = "Annual Return Resubmitted"
                },
                [WorkflowActionKeys.AnnualReturnForwardAr] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AnnualReturnForwardAr,
                    Label = "Forward to AR",
                    ToStatus = WorkflowStatusCodes.AnnualReturnPendingApproval,
                    FromStatuses = new[] { WorkflowStatusCodes.AnnualReturnFiled, WorkflowStatusCodes.AnnualReturnReturnedReExam },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.AnnualReturnFiled] = WorkflowActorRoles.DealingHand,
                        [WorkflowStatusCodes.AnnualReturnReturnedReExam] = WorkflowActorRoles.DealingHand
                    },
                    StatusMessage = "Forwarded to AR"
                },
                [WorkflowActionKeys.AnnualReturnReturnToSociety] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AnnualReturnReturnToSociety,
                    Label = "Return to Society",
                    ToStatus = WorkflowStatusCodes.AnnualReturnReturnedCorrection,
                    FromStatuses = new[] { WorkflowStatusCodes.AnnualReturnFiled },
                    ActorRoles = new Dictionary<string, string> { [WorkflowStatusCodes.AnnualReturnFiled] = WorkflowActorRoles.DealingHand },
                    RemarksRequired = true,
                    StatusMessage = "Returned to Society"
                },
                [WorkflowActionKeys.AnnualReturnApprove] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AnnualReturnApprove,
                    Label = "Approve Return",
                    ToStatus = WorkflowStatusCodes.AnnualReturnAccepted,
                    FromStatuses = new[] { WorkflowStatusCodes.AnnualReturnPendingApproval },
                    ActorRoles = new Dictionary<string, string> { [WorkflowStatusCodes.AnnualReturnPendingApproval] = WorkflowActorRoles.AssistantRegistrar },
                    StatusMessage = "Annual Return Accepted"
                },
                [WorkflowActionKeys.AnnualReturnReturnToDh] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.AnnualReturnReturnToDh,
                    Label = "Return to Dealing Hand",
                    ToStatus = WorkflowStatusCodes.AnnualReturnReturnedReExam,
                    FromStatuses = new[] { WorkflowStatusCodes.AnnualReturnPendingApproval },
                    ActorRoles = new Dictionary<string, string> { [WorkflowStatusCodes.AnnualReturnPendingApproval] = WorkflowActorRoles.AssistantRegistrar },
                    RemarksRequired = true,
                    StatusMessage = "Returned to Dealing Hand"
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
