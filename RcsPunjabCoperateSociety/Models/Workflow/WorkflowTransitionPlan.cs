using System;

namespace RcsPunjabCoperateSociety.Models.Workflow;

public sealed record WorkflowTransitionPlan(
    string ActionKey,
    string FromStatus,
    string ToStatus,
    string ActorRole,
    string ActorDisplayName,
    string AssignedRole,
    string StatusMessage,
    string? Remarks,
    DateTime ActionOn,
    string HistoryEventId,
    bool ResetFeeVerification,
    bool UpdateSubmittedOn);
