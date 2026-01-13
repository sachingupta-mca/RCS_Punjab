using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

public class WorkflowMasterSeeder
{
    private readonly IDbConnection _db;
    private readonly Dictionary<string, int> _roleCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _statusCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Guid> _permissionCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly WorkflowStatusSeed[] StatusSeeds =
    {
        new("SUBMITTED_NEW", "Submitted (New)", "actions:submitted_new", 10, "Newly submitted application awaiting scrutiny by dealing hand."),
        new("SUBMITTED_RESUBMIT", "Submitted (Resubmission)", "actions:submitted_resubmit", 20, "Application resubmitted by applicant after objections."),
        new("RETURNED_APPLICANT", "Returned to Applicant", "actions:returned_applicant", 30, "Application returned to applicant for corrections."),
        new("PENDING_ACCOUNT_VERIFY", "Pending Account Officer Verification", "actions:pending_account_verify", 40, "Awaiting fee verification by account officer."),
        new("PENDING_DR_REVIEW", "Pending Deputy Registrar Review", "actions:pending_dr_review", 50, "Deputy Registrar to review and mark jurisdiction."),
        new("PENDING_AR_REVIEW", "Pending Assistant Registrar Review", "actions:pending_ar_review", 60, "Assistant Registrar review and inspector assignment."),
        new("PENDING_INSPECTOR_VERIFY", "Pending Inspector Verification", "actions:pending_inspector_verify", 70, "Inspector to perform field verification."),
        new("PENDING_AR_APPROVAL", "Pending Assistant Registrar Approval", "actions:pending_ar_approval", 80, "Assistant Registrar to review inspector report."),
        new("PENDING_DR_APPROVAL", "Pending Deputy Registrar Approval", "actions:pending_dr_approval", 90, "Deputy Registrar final approval pending."),
        new("APPROVED_PENDING_SIGNING", "Approved - Pending Signing", "actions:approved_pending_signing", 100, "Approved by DR, awaiting AR digital signing."),
        new("REJECTED", "Rejected", "actions:rejected", 110, "Application rejected with speaking order.")
    };

    private static readonly WorkflowActionSeed[] ActionSeeds =
    {
        new("FORWARD_ACCOUNT", "Forward to Account Officer", "SUBMITTED_NEW", "PENDING_ACCOUNT_VERIFY", "dealinghand", "Dealing Hand forwards the file for fee verification."),
        new("FORWARD_ACCOUNT", "Forward to Account Officer", "SUBMITTED_RESUBMIT", "PENDING_ACCOUNT_VERIFY", "dealinghand", "Dealing Hand forwards resubmitted case for fee verification."),
        new("RESUBMIT", "Applicant Resubmission", "RETURNED_APPLICANT", "SUBMITTED_RESUBMIT", "applicant", "Applicant resubmits application after addressing objections."),
        new("FORWARD_DR", "Forward to Deputy Registrar", "PENDING_ACCOUNT_VERIFY", "PENDING_DR_REVIEW", "accountofficer", "Account Officer forwards to Deputy Registrar after fee verification."),
        new("FORWARD_AR", "Forward to Assistant Registrar", "PENDING_DR_REVIEW", "PENDING_AR_REVIEW", "deputyregistrar", "Deputy Registrar forwards case to jurisdictional Assistant Registrar."),
        new("ASSIGN_INSPECTOR", "Assign Inspector", "PENDING_AR_REVIEW", "PENDING_INSPECTOR_VERIFY", "assistantregistrar", "Assistant Registrar assigns inspector for field verification."),
        new("INSPECTOR_SUBMIT", "Submit Field Report", "PENDING_INSPECTOR_VERIFY", "PENDING_AR_APPROVAL", "inspector", "Inspector submits verification report to Assistant Registrar."),
        new("FORWARD_DR_APPROVAL", "Forward for Deputy Registrar Approval", "PENDING_AR_APPROVAL", "PENDING_DR_APPROVAL", "assistantregistrar", "Assistant Registrar forwards with inspector report for final approval.", RequiresChecklist: true),
        new("DR_FINAL_APPROVAL", "Deputy Registrar Final Approval", "PENDING_DR_APPROVAL", "APPROVED_PENDING_SIGNING", "deputyregistrar", "Deputy Registrar grants final approval and routes to AR for signing."),
        new("JOINT_REJECT", "Reject Application", "PENDING_DR_APPROVAL", "REJECTED", "deputyregistrar", "Deputy Registrar / Joint Registrar rejects the application with speaking order.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "SUBMITTED_NEW", "RETURNED_APPLICANT", "dealinghand", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "SUBMITTED_RESUBMIT", "RETURNED_APPLICANT", "dealinghand", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_DR_REVIEW", "RETURNED_APPLICANT", "deputyregistrar", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_AR_REVIEW", "RETURNED_APPLICANT", "assistantregistrar", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_AR_APPROVAL", "RETURNED_APPLICANT", "assistantregistrar", "Returns the application to the applicant with objections.", RemarksRequired: true),
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_DR_APPROVAL", "RETURNED_APPLICANT", "deputyregistrar", "Returns the application to the applicant with objections.", RemarksRequired: true)
    };

    private const string StatusUpsertSql = @"
        INSERT INTO application_workflow_status_master (status_code, display_name, assigned_permissions_id, sequence_no, description)
        VALUES (@StatusCode, @DisplayName, @PermissionId, @SequenceNo, @Description)
        ON CONFLICT (status_code) DO UPDATE
        SET display_name = EXCLUDED.display_name,
            assigned_permissions_id = EXCLUDED.assigned_permissions_id,
            sequence_no = EXCLUDED.sequence_no,
            description = EXCLUDED.description,
            is_active = TRUE;";

    private const string ActionUpsertSql = @"
        INSERT INTO application_workflow_action_master (action_code, action_name, from_status_id, to_status_id, remarks_required, requires_checklist, description)
        VALUES (@ActionCode, @ActionName, @FromStatusId, @ToStatusId, @RemarksRequired, @RequiresChecklist, @Description)
        ON CONFLICT (action_code, from_status_id) DO UPDATE
        SET to_status_id = EXCLUDED.to_status_id,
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
            var permissionId = await GetPermissionIdAsync(status.PermissionKey);
            await _db.ExecuteAsync(StatusUpsertSql, new
            {
                status.StatusCode,
                status.DisplayName,
                PermissionId = permissionId,
                status.SequenceNo,
                status.Description
            });
            _statusCache.Remove(status.StatusCode);
        }

        foreach (var action in ActionSeeds)
        {
            var roleId = await GetRoleIdAsync(action.RoleKey);
            var fromStatusId = await GetStatusIdAsync(action.FromStatus);
            var toStatusId = await GetStatusIdAsync(action.ToStatus);

            await _db.ExecuteAsync(ActionUpsertSql, new
            {
                action.ActionCode,
                action.ActionName,
                FromStatusId = fromStatusId,
                ToStatusId = toStatusId,
                RoleId = roleId,
                action.RemarksRequired,
                action.RequiresChecklist,
                action.Description
            });
        }
    }

    private async Task<int> GetRoleIdAsync(string roleKey)
    {
        if (_roleCache.TryGetValue(roleKey, out var cached))
        {
            return cached;
        }

        var id = await _db.ExecuteScalarAsync<int?>("SELECT id FROM roles WHERE role_key = @roleKey", new { roleKey });
        if (!id.HasValue)
        {
            throw new InvalidOperationException($"Role '{roleKey}' not found while seeding workflow masters.");
        }

        _roleCache[roleKey] = id.Value;
        return id.Value;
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

    private sealed record WorkflowStatusSeed(string StatusCode, string DisplayName, string PermissionKey, int SequenceNo, string Description);

    private sealed record WorkflowActionSeed(
        string ActionCode,
        string ActionName,
        string FromStatus,
        string ToStatus,
        string RoleKey,
        string Description,
        bool RemarksRequired = false,
        bool RequiresChecklist = false);
}
