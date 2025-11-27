namespace Authorization.Common.Authorization;

public static class AppPermissions
{
    //Dashboard Permissions UI
    public const string WorkspaceSuperAdminDashboard = "workspace:super_admin_dashboard";
    public const string WorkspaceAdminDashboard = "workspace:admin_dashboard";
    public const string WorkspaceNodalOfficerUserDashboard = "workspace:nodalofficer_user_dashboard";
    public const string WorkspaceRegistrarUserDashboard = "workspace:registrar_user_dashboard";
    public const string WorkspaceChiefauditorUserDashboard = "workspace:chiefauditor_user_dashboard";
    public const string WorkspaceJointregistrarUserDashboard = "workspace:jointregistrar_user_dashboard";
    public const string WorkspaceDeputyregistrarUserDashboard = "workspace:deputyregistrar_user_dashboard";
    public const string WorkspaceAssistantRegistrarUserDashboard = "workspace:assistantregistrar_user_dashboard";
    public const string WorkspaceSRAuditorUserDashboard = "workspace:srauditor_user_dashboard";
    public const string WorkspaceAuditInspectorUserDashboard = "workspace:auditinspector_user_dashboard";
    public const string WorkspaceInspectorUserDashboard = "workspace:inspector_user_dashboard";
    public const string WorkspaceAccountofficerUserDashboard = "workspace:accountofficer_user_dashboard";
    public const string WorkspaceDealingHandUserDashboard = "workspace:dealinghand_user_dashboard";
    public const string WorkspaceReturningOfficerUserDashboard = "workspace:returningofficer_user_dashboard";
    public const string WorkspaceLiquidatorUserDashboard = "workspace:liquidator_user_dashboard";
    public const string WorkspaceSocietyDashboard = "workspace:society_dashboard";
    public const string WorkspaceApplicantDashboard = "workspace:applicant_dashboard";
    
    public const string SidebarRegistration = "sidebar:registration";
    public const string SidebarAuditOfCooperativeSocieties = "sidebar:audit_of_cooperative_societies";
    public const string SidebarSettlementOfDisputes = "sidebar:settlement_of_disputes";
    public const string SidebarAppeals = "sidebar:appeals";
    public const string SidebarInspections = "sidebar:inspections";
    public const string SidebarElections = "sidebar:elections";
    public const string SidebarComplaintsGrievances = "sidebar:complaints_grievances";
    public const string SidebarAnnualReturn = "sidebar:annual_return";
    public const string SidebarAmendment = "sidebar:amendment";
    public const string SidebarLiquidation = "sidebar:liquidation";
    public const string SidebarTeamAccess = "sidebar:team_access";
    public const string SidebarUserManagement = "sidebar:user_management";
    public const string SidebarRolePermissions = "sidebar:role_permissions";
    public const string SidebarPayments = "sidebar:payments";
    public const string SidebarProfile = "sidebar:profile";
    public const string SidebarUserAccess = "sidebar:user_access";
    public const string SidebarHelpAndFaq = "sidebar:help_and_faq";

    //user Management
    // User Management permissions
    public const string UserManagementViewRoles                = "usermanagement:view_roles";
    public const string UserManagementManageRoles              = "usermanagement:manage_roles";
    public const string UserManagementViewPermissions          = "usermanagement:view_permissions";
    public const string UserManagementManagePermissions        = "usermanagement:manage_permissions";
    public const string UserManagementManageUserRoleMapping    = "usermanagement:manage_user_role_mapping";
    public const string UserManagementViewUserRoleMapping      = "usermanagement:view_user_role_mapping";
    public const string UserManagementAssignPermissions        = "usermanagement:assign_permissions";
    public const string UserManagementViewAuditLogs            = "usermanagement:view_audit_logs";
    public const string UserManagementManageSessions           = "usermanagement:manage_sessions";
    public const string UserManagementViewAllUsers             = "usermanagement:view_all_users";
    public const string UserManagementViewLimitedUsers         = "usermanagement:view_limited_users";
    public const string UserManagementManageUsers              = "usermanagement:manage_users";
    public const string UserManagementViewNotifications        = "usermanagement:view_notifications";
    public const string UserManagementManageNotifications      = "usermanagement:manage_notifications";
    public const string UserManagementManageEmailNotifications = "usermanagement:manage_email_notifications";
    public const string UserManagementManageSmsNotifications   = "usermanagement:manage_sms_notifications";
    public const string UserManagementManagePasswordReset      = "usermanagement:manage_password_reset";
    public const string UserManagementManagePasswordResetOtp   = "usermanagement:manage_password_reset_otp";
    public const string UserManagementViewLocations            = "usermanagement:view_locations";
    public const string UserManagementManageLocations          = "usermanagement:manage_locations";


    // Public & Society experiences
    public const string PublicSocietyViewPublicInformation = "publicsocietyview_public_information";
    public const string PublicSocietyApplySocietyRegistration = "publicsocietyapply_society_registration";
    public const string PublicSocietyTrackOwnCases = "publicsocietytrack_own_cases";

    // Module 1 : Registration
    public const string RegistrationCreate = "registration:create";
    public const string RegistrationRead = "registration:read";
    public const string RegistrationUpdate = "registration:update";
    public const string RegistrationApprove = "registration:approve";
    public const string RegistrationSign = "registration:sign";

    // Module 2 : Audit
    public const string AuditCreate = "audit:create";
    public const string AuditRead = "audit:read";
    public const string AuditUpdate = "audit:update";
    public const string AuditApprove = "audit:approve";

    // Module 3 : Disputes
    public const string DisputesCreate = "disputes:create";
    public const string DisputesRead = "disputes:read";
    public const string DisputesUpdate = "disputes:update";
    public const string DisputesApprove = "disputes:approve";

    // Module 4 : Appeals
    public const string AppealCreate = "appeal:create";
    public const string AppealRead = "appeal:read";
    public const string AppealUpdate = "appeal:update";
    public const string AppealApprove = "appeal:approve";

    // Module 5 : Inspection of Records
    public const string InspectionCreate = "inspection:create";
    public const string InspectionRead = "inspection:read";
    public const string InspectionUpdate = "inspection:update";
    public const string InspectionApprove = "inspection:approve";

    // Module 6 : Elections
    public const string ElectionsCreate = "elections:create";
    public const string ElectionsRead = "elections:read";
    public const string ElectionsUpdate = "elections:update";
    public const string ElectionsApprove = "elections:approve";
    public const string ElectionsSign = "elections:sign";

    // Module 7 : Complaints / Grievances
    public const string ComplaintsCreate = "complaints:create";
    public const string ComplaintsRead = "complaints:read";
    public const string ComplaintsUpdate = "complaints:update";
    public const string ComplaintsApprove = "complaints:approve";

    // Module 8 : Annual Return Filing
    public const string AnnualReturnCreate = "annual_return:create";
    public const string AnnualReturnRead = "annual_return:read";
    public const string AnnualReturnUpdate = "annual_return:update";
    public const string AnnualReturnApprove = "annual_return:approve";
    public const string AnnualReturnSign = "annual_return:sign";

    // Module 9 : Amendments of Bye-Laws
    public const string AmendmentCreate = "amendment:create";
    public const string AmendmentRead = "amendment:read";
    public const string AmendmentUpdate = "amendment:update";
    public const string AmendmentApprove = "amendment:approve";
    public const string AmendmentSign = "amendment:sign";

    // Module 10 : Liquidation
    public const string LiquidationCreate = "liquidation:create";
    public const string LiquidationRead = "liquidation:read";
    public const string LiquidationUpdate = "liquidation:update";
    public const string LiquidationApprove = "liquidation:approve";
    public const string LiquidationSign = "liquidation:sign";

    // Elections / Liquidation special actors
    public const string ManageAssignedElection = "manage_assigned_election";
    public const string ManageAssignedLiquidation = "manage_assigned_liquidation";

    // Administration & configuration
    public const string ManageBusinessConfiguration = "manage:business_configuration";
    public const string ManageSystemSecurity = "manage:system_security";
    public const string ManageReports = "manage:reports";
    public const string ViewSystemWideData = "view_system_wide_data";
}
