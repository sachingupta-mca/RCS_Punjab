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
    bool UpdateSubmittedOn,

    // adding fields to this for moving service logic from repository to service
    // bool IsAmendment =false,
    // bool IsLocked =true,
    int RegistrationStatusId =0,
    string Module = "");
    
