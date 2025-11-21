namespace Authorization.Common.Authorization;

public static class AppPermissions
{
    //Dashboard Permissions UI
    public const string UIViewSuperAdminDashboard = "ui_view_super_admin_dashboard";
    public const string UIViewAdminDashboard = "ui_view_admin_dashboard";
    public const string UIViewNodalOfficerUserDashboard = "ui_view_nodalofficer_user_dashboard";
    public const string UIViewRegistrarUserDashboard = "ui_view_registrar_user_dashboard";
    public const string UIViewChiefauditorUserDashboard = "ui_view_chiefauditor_user_dashboard";
    public const string UIViewJointregistrarUserDashboard = "ui_view_jointregistrar_user_dashboard";
    public const string UIViewDeputyregistrarUserDashboard = "ui_view_deputyregistrar_user_dashboard";
    public const string UIViewAssistantRegistrarUserDashboard = "ui_view_assistantregistrar_user_dashboard";
    public const string UIViewSRAuditorUserDashboard = "ui_view_srauditor_user_dashboard";
    public const string UIViewAuditInspectorUserDashboard = "ui_view_auditinspector_user_dashboard";
    public const string UIViewInspectorUserDashboard = "ui_view_inspector_user_dashboard";
    public const string UIViewAccountofficerUserDashboard = "ui_view_accountofficer_user_dashboard";
    public const string UIViewDealingHandUserDashboard = "ui_view_dealinghand_user_dashboard";
    public const string UIViewReturningOfficerUserDashboard = "ui_view_returningofficer_user_dashboard";
    public const string UIViewLiquidatorUserDashboard = "ui_view_liquidator_user_dashboard";
    public const string UIViewSocietyDashboard = "ui_view_society_dashboard";
    public const string UIViewApplicantDashboard = "ui_view_Applicant_dashboard";
    

    //user Management
    public const string ViewRoles = "view_roles";
    public const string ManageRoles = "manage_roles";
    public const string ViewPermissions = "view_permissions";
    public const string ManagePermissions = "manage_permissions";
    public const string ManageUserRoleMapping = "manage_user_role_mapping";
    public const string ViewUserRoleMapping = "view_user_role_mapping";
    public const string AssignPermissions = "assign_permissions";
    public const string WorkspaceAdmin = "workspace:admin";
    public const string WorkspaceNodal = "workspace:nodal";
    public const string WorkspaceInternal = "workspace:internal";
    public const string ViewAuditLogs = "view_audit_logs";
    public const string ManageSessions = "manage_sessions";
    public const string ViewAllUsers = "view_all_users";
    public const string ViewLimitedUsers = "view_limited_users";
    public const string ManageUsers = "manage_users";
    public const string ViewNotifications = "view_notifications";
    public const string ManageNotifications = "manage_notifications";
    public const string ManageEmailNotifications = "manage_email_notifications";
    public const string ManageSmsNotifications = "manage_sms_notifications";
    public const string ManagePasswordReset = "manage_password_reset";
    public const string ManagePasswordResetOtp = "manage_password_reset_otp";
    public const string ViewLocations = "view_locations";
    public const string ManageLocations = "manage_locations";

    // Public & Society experiences
    public const string ViewPublicInformation = "view_public_information";
    public const string ApplySocietyRegistration = "apply_society_registration";
    public const string TrackOwnCases = "track_own_cases";

    // Module 1 : Registration
    public const string RegistrationCreate = "registration_create";
    public const string RegistrationRead = "registration_read";
    public const string RegistrationUpdate = "registration_update";
    public const string RegistrationApprove = "registration_approve";
    public const string RegistrationSign = "registration_sign";

    // Module 2 : Audit
    public const string AuditCreate = "audit_create";
    public const string AuditRead = "audit_read";
    public const string AuditUpdate = "audit_update";
    public const string AuditApprove = "audit_approve";

    // Module 3 : Disputes
    public const string DisputesCreate = "disputes_create";
    public const string DisputesRead = "disputes_read";
    public const string DisputesUpdate = "disputes_update";
    public const string DisputesApprove = "disputes_approve";

    // Module 4 : Appeals
    public const string AppealCreate = "appeal_create";
    public const string AppealRead = "appeal_read";
    public const string AppealUpdate = "appeal_update";
    public const string AppealApprove = "appeal_approve";

    // Module 5 : Inspection of Records
    public const string InspectionCreate = "inspection_create";
    public const string InspectionRead = "inspection_read";
    public const string InspectionUpdate = "inspection_update";
    public const string InspectionApprove = "inspection_approve";

    // Module 6 : Elections
    public const string ElectionsCreate = "elections_create";
    public const string ElectionsRead = "elections_read";
    public const string ElectionsUpdate = "elections_update";
    public const string ElectionsApprove = "elections_approve";
    public const string ElectionsSign = "elections_sign";

    // Module 7 : Complaints / Grievances
    public const string ComplaintsCreate = "complaints_create";
    public const string ComplaintsRead = "complaints_read";
    public const string ComplaintsUpdate = "complaints_update";
    public const string ComplaintsApprove = "complaints_approve";

    // Module 8 : Annual Return Filing
    public const string AnnualReturnCreate = "annual_return_create";
    public const string AnnualReturnRead = "annual_return_read";
    public const string AnnualReturnUpdate = "annual_return_update";
    public const string AnnualReturnApprove = "annual_return_approve";
    public const string AnnualReturnSign = "annual_return_sign";

    // Module 9 : Amendments of Bye-Laws
    public const string AmendmentCreate = "amendment_create";
    public const string AmendmentRead = "amendment_read";
    public const string AmendmentUpdate = "amendment_update";
    public const string AmendmentApprove = "amendment_approve";
    public const string AmendmentSign = "amendment_sign";

    // Module 10 : Liquidation
    public const string LiquidationCreate = "liquidation_create";
    public const string LiquidationRead = "liquidation_read";
    public const string LiquidationUpdate = "liquidation_update";
    public const string LiquidationApprove = "liquidation_approve";
    public const string LiquidationSign = "liquidation_sign";

    // Elections / Liquidation special actors
    public const string ManageAssignedElection = "manage_assigned_election";
    public const string ManageAssignedLiquidation = "manage_assigned_liquidation";

    // Administration & configuration
    public const string ManageBusinessConfiguration = "manage_business_configuration";
    public const string ManageSystemSecurity = "manage_system_security";
    public const string ManageReports = "manage_reports";
    public const string ViewSystemWideData = "view_system_wide_data";
}
