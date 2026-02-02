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
        new("DRAFT", "Draft", 5, "Application in draft state."),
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
        new("REJECTED", "Rejected", 110, "Application rejected with speaking order."),
        new("WF_START", "Workflow Start", 0, "Virtual start state before first submit"),
        new("AMEND_DRAFT", "Amendment Draft", 120, "Amendment is saved as DRAFT"),
        new("AMEND_SUBMITTED", "Amendment Submitted", 10, "Submitted by society"),
        new("AMEND_AR_PENDING", "Pending with Assistant Registrar", 15, "Amendment pending with Assistant Registrar for scrutiny"),
        new("AMEND_RETURNED_SOCIETY", "Returned to Society", 20, "Returned for correction"),
        new("AMEND_APPROVED", "Amendment Approved", 30, "Approved by registrar"),
        new("AMEND_REJECTED", "Amendment Rejected", 40, "Rejected by registrar"),
		
        // Audit Calendar Module
        new("AC_DRAFT", "Audit Calendar Draft for Audit Inspector", 120, "Application is saved as DRAFT"),
        new("AC_SUBMITTED", "Audit Calendar Submitted", 130, "Application is Submitted"),
        new("AC_PENDING_SR_AUDITOR", "Audit Calendar send to Sr. Auditor", 140, "Sr. Auditor to review Audit Calendar"),
        new("AC_RETURNED_TO_INSPECTOR", "Audit Calendar Returned to Inspector", 150, "Sr. Auditor returned Audit Calendar to Inspector"),
        new("AC_PENDING_AUDIT_OFFICER", "Audit Calendar send to Audit Officer", 150, "Audit Officer takes the final call whether to accept or reject"),
		new("AC_APPROVED", "Audit Calendar Approved", 160, "Audit Officer Approves"),
        new("AC_REJECTED", "Audit Calendar Rejected", 170, "Audit Officer Rejected")

    };

    private static readonly WorkflowActionSeed[] ActionSeeds =
    {
        new("SUBMIT", "Submit Application", "DRAFT", "SUBMITTED_NEW", "registration:submit_application", "Submit application for registration."),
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
        new("RETURN_APPLICANT", "Return to Applicant", "PENDING_DR_APPROVAL", "RETURNED_APPLICANT", "actions:pending_dr_approval", "Returns the application to the applicant with objections.", RemarksRequired: true),
        
        // new("AMEND_SUBMIT", "Submit Amendment", "AMEND_DRAFT", "AMEND_AR_PENDING", "amendment:society:save", "Submit amendment from draft to AR pending"),
         new("AMEND_SUBMIT", "Submit Amendment", null, "AMEND_AR_PENDING", "amendment:society:save", "Submit amendment from draft to AR pending"),
        new("AMEND_RESUBMIT", "Resubmit Amendment", "AMEND_RETURNED_SOCIETY", "AMEND_AR_PENDING", "amendment:society:save", "Resubmit amendment after corrections", RemarksRequired: false),
        new("AMEND_RETURN", "Return to Society", "AMEND_AR_PENDING", "AMEND_RETURNED_SOCIETY", "amendment:ar:return", "Return amendment to society for correction", RemarksRequired: true),
        new("AMEND_APPROVE", "Approve Amendment", "AMEND_AR_PENDING", "AMEND_APPROVED", "amendment:ar:approve", "Approve amendment", RemarksRequired: false),
        new("AMEND_REJECT", "Reject Amendment", "AMEND_AR_PENDING", "AMEND_REJECTED", "amendment:ar:reject", "Reject amendment with speaking order", RemarksRequired: true),
		
        // Audit Calendar Module
        new("AC_SUBMIT", "Audit Calendar Submission", "AC_DRAFT", "AC_PENDING_SR_AUDITOR", "actions:audit_calendar_submit", "Audit Inspector Creates and Submits Audit Calendar Application"),
        new("AC_RESUBMIT", "Audit Calendar Re Submission", "AC_RETURNED_TO_INSPECTOR", "AC_PENDING_SR_AUDITOR", "actions:audit_calendar_submit", "Audit Inspector Re Submits Returned Calendar"),
        new("AC_RETURN", "Audit Calendar Returned", "AC_PENDING_SR_AUDITOR", "AC_RETURNED_TO_INSPECTOR", "actions:audit_calendar_return", "Sr. Auditor Returns the Audit Calendar to Audit Inspector", RemarksRequired: true),
        new("AC_FORWARD_AO", "Forward to Audit Inspector", "AC_PENDING_SR_AUDITOR", "AC_PENDING_AUDIT_OFFICER", "actions:audit_calendar_forward_to_ao", "Sr. Auditor verifies and forward it to AO for approval"),
        new("AC_APPROVED", "Audit Officer Approves", "AC_PENDING_AUDIT_OFFICER", "AC_APPROVED", "actions:audit_calendar_approval", "Audit Officer Verifies and Approves the Audit Calendar", RemarksRequired: true),
        new("AC_REJECTED", "Audit Officer Rejected", "AC_PENDING_AUDIT_OFFICER", "AC_REJECTED", "actions:audit_calendar_approval", "Audit Officer Verifies and Reject the Audit Calendar", RemarksRequired: true)
};

    private const string StatusUpsertSql = @"
        INSERT INTO application_workflow_status_master (status_code, display_name, sequence_no, description)
        VALUES (@StatusCode, @DisplayName, @SequenceNo, @Description)
        ON CONFLICT (status_code) DO UPDATE
        SET display_name = EXCLUDED.display_name,
            sequence_no = EXCLUDED.sequence_no,
            description = EXCLUDED.description,
            is_active = TRUE;";

    private const string ActionInsertSql = @"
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
            @Description);";

    private const string ActionUpdateSql = @"
        UPDATE application_workflow_action_master 
        SET action_name = @ActionName,
            to_status_id = @ToStatusId,
            assigned_permissions_id = @PermissionId,
            remarks_required = @RemarksRequired,
            requires_checklist = @RequiresChecklist,
            description = @Description,
            is_active = TRUE
        WHERE action_code = @ActionCode 
          AND (from_status_id = @FromStatusId OR (from_status_id IS NULL AND @FromStatusId IS NULL));";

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
            // var fromStatusId = await GetStatusIdAsync(action.FromStatus);
            int? fromStatusId = null;

if (!string.IsNullOrWhiteSpace(action.FromStatus))
{
    fromStatusId = await GetStatusIdAsync(action.FromStatus);
}

            var toStatusId = await GetStatusIdAsync(action.ToStatus);
            var permissionId = await GetPermissionIdAsync(action.PermissionKey);

            var param = new
            {
                action.ActionCode,
                action.ActionName,
                FromStatusId = fromStatusId,
                ToStatusId = toStatusId,
                PermissionId = permissionId,
                action.RemarksRequired,
                action.RequiresChecklist,
                action.Description
            };

            var rowsAffected = await _db.ExecuteAsync(ActionUpdateSql, param);
            if (rowsAffected == 0)
            {
                await _db.ExecuteAsync(ActionInsertSql, param);
            }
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
