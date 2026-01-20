using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public record WorkflowStatusDefinition(string Status, string DisplayName, string AssignedRole, string Description);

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
                [WorkflowStatusCodes.ReturnedApplicant] = new(WorkflowStatusCodes.ReturnedApplicant, "Returned to Applicant", WorkflowActorRoles.Applicant, "Applicant must address objections and resubmit."),
                [WorkflowStatusCodes.Rejected] = new(WorkflowStatusCodes.Rejected, "Rejected", WorkflowActorRoles.JointRegistrar, "Application rejected with speaking order."),
                // =======================
// AMENDMENT WORKFLOW STATUSES
// =======================

["DRAFT"] = new WorkflowStatusDefinition(
    "DRAFT",
    "Draft",
    WorkflowActorRoles.Applicant,
    "Draft amendment saved by society."),

["AMEND_AR_PENDING"] = new WorkflowStatusDefinition(
    "AMEND_AR_PENDING",
    "Pending with Assistant Registrar",
    WorkflowActorRoles.AssistantRegistrar,
    "Amendment pending with Assistant Registrar for scrutiny."),

["AMEND_RETURNED_SOCIETY"] = new WorkflowStatusDefinition(
    "AMEND_RETURNED_SOCIETY",
    "Returned to Society",
    WorkflowActorRoles.Applicant,
    "Returned to society for correction."),

["AMEND_APPROVED"] = new WorkflowStatusDefinition(
    "AMEND_APPROVED",
    "Approved",
    WorkflowActorRoles.AssistantRegistrar,
    "Amendment approved."),

["AMEND_REJECTED"] = new WorkflowStatusDefinition(
    "AMEND_REJECTED",
    "Rejected",
    WorkflowActorRoles.AssistantRegistrar,
    "Amendment rejected."),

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
                    FromStatuses = new [] { WorkflowStatusCodes.SubmittedNew, WorkflowStatusCodes.SubmittedResubmit },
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
                    FromStatuses = new []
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
                    FromStatuses = new []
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
                    FromStatuses = new [] { WorkflowStatusCodes.ReturnedApplicant },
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
                    FromStatuses = new [] { WorkflowStatusCodes.PendingAccountVerify },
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
                    FromStatuses = new [] { WorkflowStatusCodes.PendingDrReview },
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
                    FromStatuses = new [] { WorkflowStatusCodes.PendingArReview },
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
                    FromStatuses = new [] { WorkflowStatusCodes.PendingInspectorVerify },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingInspectorVerify] = WorkflowActorRoles.Inspector
                    },
                    StatusMessage = "Inspector report submitted."
                },
                [WorkflowActionKeys.ForwardDrApproval] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.ForwardDrApproval,
                    Label = "Forward for DR Approval",
                    ToStatus = WorkflowStatusCodes.PendingDrApproval,
                    FromStatuses = new [] { WorkflowStatusCodes.PendingArApproval },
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
                    FromStatuses = new [] { WorkflowStatusCodes.PendingDrApproval },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingDrApproval] = WorkflowActorRoles.DeputyRegistrar
                    },
                    StatusMessage = "Final approval granted. Pending digital signing."
                },
                [WorkflowActionKeys.JointReject] = new WorkflowActionDefinition
                {
                    Key = WorkflowActionKeys.JointReject,
                    Label = "Reject Application",
                    ToStatus = WorkflowStatusCodes.Rejected,
                    FromStatuses = new [] { WorkflowStatusCodes.PendingDrApproval },
                    ActorRoles = new Dictionary<string, string>
                    {
                        [WorkflowStatusCodes.PendingDrApproval] = WorkflowActorRoles.DeputyRegistrar
                    },
                    RemarksRequired = true,
                    StatusMessage = "Application rejected."
                },

                ["AMEND_SUBMIT"] = new WorkflowActionDefinition
{
    Key = "AMEND_SUBMIT",
    Label = "Submit Amendment",
    ToStatus = "AMEND_AR_PENDING",
    FromStatuses = new[]
    {
        "DRAFT",
        "AMEND_SUBMITTED"
    },
    ActorRoles = new Dictionary<string, string>
    {
        ["DRAFT"] = WorkflowActorRoles.Applicant,
        ["AMEND_SUBMITTED"] = WorkflowActorRoles.Applicant
    },
    StatusMessage = "Amendment submitted and moved to Assistant Registrar."
},

["AMEND_RETURN"] = new WorkflowActionDefinition
{
    Key = "AMEND_RETURN",
    Label = "Return Amendment to Society",
    ToStatus = "AMEND_RETURNED_SOCIETY",
    FromStatuses = new[]
    {
        "AMEND_AR_PENDING"
    },
    ActorRoles = new Dictionary<string, string>
    {
        ["AMEND_AR_PENDING"] = WorkflowActorRoles.AssistantRegistrar
    },
    RemarksRequired = true,
    StatusMessage = "Amendment returned to society for correction."
},

["AMEND_APPROVE"] = new WorkflowActionDefinition
{
    Key = "AMEND_APPROVE",
    Label = "Approve Amendment",
    ToStatus = "AMEND_APPROVED",
    FromStatuses = new[]
    {
        "AMEND_AR_PENDING"
    },
    ActorRoles = new Dictionary<string, string>
    {
        ["AMEND_AR_PENDING"] = WorkflowActorRoles.AssistantRegistrar
    },
    StatusMessage = "Amendment approved."
},

["AMEND_REJECT"] = new WorkflowActionDefinition
{
    Key = "AMEND_REJECT",
    Label = "Reject Amendment",
    ToStatus = "AMEND_REJECTED",
    FromStatuses = new[]
    {
        "AMEND_AR_PENDING"
    },
    ActorRoles = new Dictionary<string, string>
    {
        ["AMEND_AR_PENDING"] = WorkflowActorRoles.AssistantRegistrar
    },
    RemarksRequired = true,
    StatusMessage = "Amendment rejected."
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
