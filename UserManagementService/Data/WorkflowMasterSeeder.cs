using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

public class WorkflowMasterSeeder
{
    private readonly IDbConnection _db;
    private readonly Dictionary<string, int> _statusCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Guid> _permissionCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly WorkflowStatusSeed[] StatusSeeds =
    {
        new("SUBMITTED_NEW", "Submitted (New)", 10, "Newly submitted application awaiting scrutiny by dealing hand."),
        new("SUBMITTED_RESUBMIT", "Submitted (Resubmission)", 20, "Application resubmitted by applicant after objections."),
        new("RETURNED_APPLICANT", "Returned to Applicant", 30, "Application returned to applicant for corrections."),
        new("PENDING_ACCOUNT_VERIFY", "Pending Account Officer Verification", 40, "Awaiting fee verification by account officer."),
        new("PENDING_DR_REVIEW", "Pending Deputy Registrar Review", 50, "Deputy Registrar to review and mark jurisdiction."),
        new("PENDING_AR_REVIEW", "Pending Assistant Registrar Review", 60, "Assistant Registrar review and inspector assignment."),
        new("PENDING_INSPECTOR_VERIFY", "Pending Inspector Verification", 70, "Inspector to perform field verification."),
        new("PENDING_AR_APPROVAL", "Pending Assistant Registrar Approval", 80, "Assistant Registrar to review inspector report."),
        new("PENDING_DR_APPROVAL", "Pending Deputy Registrar Approval", 90, "Deputy Registrar final approval pending."),
        new("APPROVED_PENDING_SIGNING", "Approved - Pending Signing", 100, "Approved by DR, awaiting AR digital signing."),
        new("REJECTED", "Rejected", 110, "Application rejected with speaking order.")
    };

    private static readonly WorkflowActionSeed[] ActionSeeds =
    {
        new("FORWARD_ACCOUNT", "Forward to Account Officer", "SUBMITTED_NEW", "PENDING_ACCOUNT_VERIFY", "actions:submitted_new", "Dealing Hand forwards the file for fee verification."),
        new("FORWARD_ACCOUNT", "Forward to Account Officer", "SUBMITTED_RESUBMIT", "PENDING_ACCOUNT_VERIFY", "actions:submitted_resubmit", "Dealing Hand forwards resubmitted case for fee verification."),
        new("RESUBMIT", "Applicant Resubmission", "RETURNED_APPLICANT", "SUBMITTED_RESUBMIT", "actions:returned_applicant", "Applicant resubmits application after addressing objections."),
        new("FORWARD_DR", "Forward to Deputy Registrar", "PENDING_ACCOUNT_VERIFY", "PENDING_DR_REVIEW", "actions:pending_account_verify", "Account Officer forwards to Deputy Registrar after fee verification."),
        new("FORWARD_AR", "Forward to Assistant Registrar", "PENDING_DR_REVIEW", "PENDING_AR_REVIEW", "actions:pending_dr_review", "Deputy Registrar forwards case to jurisdictional Assistant Registrar."),
        new("ASSIGN_INSPECTOR", "Assign Inspector", "PENDING_AR_REVIEW", "PENDING_INSPECTOR_VERIFY", "actions:pending_ar_review", "Assistant Registrar assigns inspector for field verification."),
        new("INSPECTOR_SUBMIT", "Submit Field Report", "PENDING_INSPECTOR_VERIFY", "PENDING_AR_APPROVAL", "actions:pending_inspector_verify", "Inspector submits verification report to Assistant Registrar."),
        new("FORWARD_DR_APPROVAL", "Forward for Deputy Registrar Approval", "PENDING_AR_APPROVAL", "PENDING_DR_APPROVAL", "actions:pending_ar_approval", "Assistant Registrar forwards with inspector report for final approval.", RequiresChecklist: true),
        new("DR_FINAL_APPROVAL", "Deputy Registrar Final Approval", "PENDING_DR_APPROVAL", "APPROVED_PENDING_SIGNING", "actions:pending_dr_approval", "Deputy Registrar grants final approval and routes to AR for signing."),
        new("JOINT_REJECT", "Reject Application", "PENDING_DR_APPROVAL", "REJECTED", "actions:pending_dr_approval", "Deputy Registrar / Joint Registrar rejects the application with speaking order.", RemarksRequired: true),
        new("RETURN_PREVIOUS", "Send Back to Previous Officer", "PENDING_ACCOUNT_VERIFY", "SUBMITTED_NEW", "actions:pending_account_verify", "Send back to the previous officer for correction or review.", RemarksRequired: true),
        new("RETURN_PREVIOUS", "Send Back to Previous Officer", "PENDING_DR_REVIEW", "PENDING_ACCOUNT_VERIFY", "actions:pending_dr_review", "Send back to the previous officer for correction or review.", RemarksRequired: true),
        new("RETURN_PREVIOUS", "Send Back to Previous Officer", "PENDING_AR_REVIEW", "PENDING_DR_REVIEW", "actions:pending_ar_review", "Send back to the previous officer for correction or review.", RemarksRequired: true),
        new("RETURN_PREVIOUS", "Send Back to Previous Officer", "PENDING_INSPECTOR_VERIFY", "PENDING_AR_REVIEW", "actions:pending_inspector_verify", "Send back to the previous officer for correction or review.", RemarksRequired: true),
        new("RETURN_PREVIOUS", "Send Back to Previous Officer", "PENDING_AR_APPROVAL", "PENDING_INSPECTOR_VERIFY", "actions:pending_ar_approval", "Send back to the previous officer for correction or review.", RemarksRequired: true),
        new("RETURN_PREVIOUS", "Send Back to Previous Officer", "PENDING_DR_APPROVAL", "PENDING_AR_APPROVAL", "actions:pending_dr_approval", "Send back to the previous officer for correction or review.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "SUBMITTED_NEW", "RETURNED_APPLICANT", "actions:submitted_new", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "SUBMITTED_RESUBMIT", "RETURNED_APPLICANT", "actions:submitted_resubmit", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_DR_REVIEW", "RETURNED_APPLICANT", "actions:pending_dr_review", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_AR_REVIEW", "RETURNED_APPLICANT", "actions:pending_ar_review", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_AR_APPROVAL", "RETURNED_APPLICANT", "actions:pending_ar_approval", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_DR_APPROVAL", "RETURNED_APPLICANT", "actions:pending_dr_approval", "Returns the application to the applicant with objections.", RemarksRequired: true)
    };

    private const string StatusUpsertSql = @"
        INSERT INTO application_workflow_status_master (status_code, display_name, sequence_no, description)
        VALUES (@StatusCode, @DisplayName, @SequenceNo, @Description)
        ON CONFLICT (status_code) DO UPDATE
        SET display_name = EXCLUDED.display_name,
            sequence_no = EXCLUDED.sequence_no,
            description = EXCLUDED.description,
            is_active = TRUE;";

    private const string ActionUpsertSql = @"
        INSERT INTO application_workflow_action_master (
            action_code,
            action_name,
            from_status_id,
            to_status_id,
            assigned_permissions_id,
            remarks_required,
            requires_checklist,
            description)
        VALUES (
            @ActionCode,
            @ActionName,
            @FromStatusId,
            @ToStatusId,
            @PermissionId,
            @RemarksRequired,
            @RequiresChecklist,
            @Description)
        ON CONFLICT (action_code, from_status_id) DO UPDATE
        SET to_status_id = EXCLUDED.to_status_id,
            assigned_permissions_id = EXCLUDED.assigned_permissions_id,
            remarks_required = EXCLUDED.remarks_required,
            requires_checklist = EXCLUDED.requires_checklist,
            description = EXCLUDED.description,
            is_active = TRUE;";

    public WorkflowMasterSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        foreach (var status in StatusSeeds)
        {
            await _db.ExecuteAsync(StatusUpsertSql, new
            {
                status.StatusCode,
                status.DisplayName,
                status.SequenceNo,
                status.Description
            });
            _statusCache.Remove(status.StatusCode);
        }

        foreach (var action in ActionSeeds)
        {
            var fromStatusId = await GetStatusIdAsync(action.FromStatus);
            var toStatusId = await GetStatusIdAsync(action.ToStatus);
            var permissionId = await GetPermissionIdAsync(action.PermissionKey);

            await _db.ExecuteAsync(ActionUpsertSql, new
            {
                action.ActionCode,
                action.ActionName,
                FromStatusId = fromStatusId,
                ToStatusId = toStatusId,
                PermissionId = permissionId,
                action.RemarksRequired,
                action.RequiresChecklist,
                action.Description
            });
        }
    }

    private async Task<Guid> GetPermissionIdAsync(string permissionKey)
    {
        if (_permissionCache.TryGetValue(permissionKey, out var cached))
        {
            return cached;
        }

        var id = await _db.ExecuteScalarAsync<Guid?>("SELECT id FROM permissions WHERE permission_key = @permissionKey", new { permissionKey });
        if (!id.HasValue)
        {
            throw new InvalidOperationException($"Permission '{permissionKey}' not found while seeding workflow masters.");
        }

        _permissionCache[permissionKey] = id.Value;
        return id.Value;
    }

    private async Task<int> GetStatusIdAsync(string statusCode)
    {
        if (_statusCache.TryGetValue(statusCode, out var cached))
        {
            return cached;
        }

        var id = await _db.ExecuteScalarAsync<int?>("SELECT status_id FROM application_workflow_status_master WHERE status_code = @statusCode", new { statusCode });
        if (!id.HasValue)
        {
            throw new InvalidOperationException($"Workflow status '{statusCode}' not found. Seed statuses before actions.");
        }

        _statusCache[statusCode] = id.Value;
        return id.Value;
    }

    private sealed record WorkflowStatusSeed(string StatusCode, string DisplayName, int SequenceNo, string Description);

    private sealed record WorkflowActionSeed(
        string ActionCode,
        string ActionName,
        string FromStatus,
        string ToStatus,
        string PermissionKey,
        string Description,
        bool RemarksRequired = false,
        bool RequiresChecklist = false);
}
