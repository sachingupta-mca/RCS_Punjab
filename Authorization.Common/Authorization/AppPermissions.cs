namespace Authorization.Common.Authorization;

public static class AppPermissions
{
    //Dashboard Permissions UI
    public const string WorkspaceDashboard = "workspace:dashboard";
    public const string WorksCenterViewAllModulesData = "workscenter:view_all_modules_data";        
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
    public const string TypeOfSociety = "sidebar:type_of_society";
    public const string ApplicableAct = "sidebar:applicable_act";
    public const string LocationDirectory = "sidebar:location_directory";

    // User Management permissions
    public const string RolePermissionAssign                   = "rolepermission:assign";
    public const string RolePermissionAssignBulk               = "rolepermission:assign_bulk";
    public const string RolePermissionRemove                   = "rolepermission:remove";
    public const string RolePermissionRemoveBulk               = "rolepermission:remove_bulk";
    public const string RolePermissionViewForRole              = "rolepermission:view_for_role";
    public const string RolePermissionViewForUser              = "rolepermission:view_for_user";    
    
    public const string UserManagementManagePermissions        = "usermanagement:manage_permissions";
    public const string UserManagementViewPermissions          = "usermanagement:view_permissions";
    public const string UserManagementManageSessions           = "usermanagement:manage_sessions";
    public const string AuthUpdateProfile                      = "auth:update_profile";
    public const string AuthPasswordReset                      = "auth:password_reset";
    public const string AuthMobileReset                        = "auth:mobile_reset";
    public const string AuthEmailReset                         = "auth:email_reset";
    public const string AuditViewDbLogs                        = "audit:view_db_logs";
    public const string AuditViewLogFiles                      = "audit:view_log_files";
    public const string AuditViewLogFileContent                = "audit:view_log_file_content";
    public const string UserManagementViewNotifications        = "usermanagement:view_notifications";
    public const string UserManagementManageEmailNotifications = "usermanagement:manage_email_notifications";
    public const string UserManagementManageSmsNotifications   = "usermanagement:manage_sms_notifications";

    // Location permissions
    public const string LocationViewHierarchy                  = "location:view_hierarchy";
    public const string LocationViewStates                     = "location:view_states";
    public const string LocationViewState                      = "location:view_state";
    public const string LocationCreateState                    = "location:create_state";
    public const string LocationUpdateState                    = "location:update_state";
    public const string LocationDeleteState                    = "location:delete_state";
    public const string LocationViewDistricts                  = "location:view_districts";
    public const string LocationCreateDistrict                 = "location:create_district";
    public const string LocationUpdateDistrict                 = "location:update_district";
    public const string LocationDeleteDistrict                 = "location:delete_district";
    public const string LocationViewTehsils                    = "location:view_tehsils";
    public const string LocationCreateTehsil                   = "location:create_tehsil";
    public const string LocationUpdateTehsil                   = "location:update_tehsil";
    public const string LocationDeleteTehsil                   = "location:delete_tehsil";
    public const string LocationViewCircles                    = "location:view_circles";
    public const string LocationCreateCircle                   = "location:create_circle";
    public const string LocationUpdateCircle                   = "location:update_circle";
    public const string LocationDeleteCircle                   = "location:delete_circle";
    
    // User permissions
    public const string UserViewByMobile                       = "user:view_by_mobile";
    public const string UserViewByEmail                        = "user:view_by_email";
    public const string UserViewUnderScope                     = "user:view_under_scope";
    public const string UserViewUnderScopeById                 = "user:view_under_scope_by_id";
    public const string UserViewUnderScopeByName               = "user:view_under_scope_by_name";
    public const string UserViewAll                            = "user:view_all";
    public const string UserViewById                           = "user:view_by_id";
    public const string UserViewByName                         = "user:view_by_name";
    public const string UserCreate                             = "user:create";
    public const string UserResetPassword                      = "user:reset_password";
    public const string UserUpdate                             = "user:update";
    public const string UserDeactivate                         = "user:deactivate";
    public const string UserActivate                           = "user:activate";
    public const string UserDelete                             = "user:delete";
    
    // User role permissions
    public const string UserRoleAssign                         = "userrole:assign";
    public const string UserRoleRemove                         = "userrole:remove";
    public const string UserRoleViewForUser                    = "userrole:view_for_user";
    public const string UserRoleViewAssignableUsers            = "userrole:view_assignable_users";
    
    // Role permissions
    public const string RoleCreate                             = "role:create";
    public const string RoleViewAll                            = "role:view_all";
    public const string RoleViewById                           = "role:view_by_id";
    public const string RoleUpdate                             = "role:update";
    public const string RoleDelete                             = "role:delete";
    
    // Public & Society experiences
    public const string PublicSocietyViewPublicInformation = "publicsocietyview_public_information";
    public const string PublicSocietyApplySocietyRegistration = "publicsocietyapply_society_registration";
    public const string PublicSocietyTrackOwnCases = "publicsocietytrack_own_cases";

    // Module 1 : Registration
    public const string RegistrationUpdate = "registration:update";
    public const string RegistrationDelete = "registration:delete";
    public const string RegistrationSaveSocietyContactDetails = "registration:save_society_contact_details";
    public const string RegistrationUpdateSocietyContactDetails = "registration:update_society_contact_details";
    public const string RegistrationSaveMembers = "registration:save_members";
    public const string RegistrationSaveDocumentsAndFees = "registration:save_documents_and_fees";
    public const string RegistrationSubmitApplication = "registration:submit_application";
    public const string RegistrationViewById = "registration:view_by_id";
    public const string RegistrationViewByApplicant = "registration:view_by_applicant";
    public const string RegistrationDeleteDraft = "registration:delete_draft";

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

    //Calendar Management
    public const string AuditCalendarCreate = "AuditCalendar:Create";
    public const string AuditCalendarUpdate = "AuditCalendar:Update";
    public const string AuditCalendarInspectorView = "AuditCalendar:InspectorView";
    public const string AuditCalendarDelete = "AuditCalendar:Delete";
    public const string AuditCalendarSrAuditorStatusUpdate = "AuditCalendar:SrAuditorStatusUpdate";
    public const string AuditCalendarAuditOfficerStatusUpdate = "AuditCalendar:AuditOfficerStatusUpdate";
    public const string AuditCalendarAuditOfficerReportUpdate = "AuditCalendar:AuditOfficerReportUpdate";
    public const string AuditCalendarSrAuditorReportUpdate = "AuditCalendar:SrAuditorReportUpdate";

    // Audit Report Verification Management
    public const string AuditReportAuditOfficerStatusUpdate = "AuditReport:AuditOfficerStatusUpdate";
    public const string AuditReportSrAuditorStatusUpdate = "AuditReport:SrAuditorStatusUpdate";
    public const string AuditReportChiefAuditorStatusUpdate = "AuditReport:ChiefAuditorStatusUpdate";
    public const string AuditReportSrAuditorView = "AuditReport:SrAuditorView ";
    public const string AuditReportAuditOfficerView = "AuditReport:AuditOfficerView";
    public const string AuditReportChiefAuditorView = "AuditReport:ChiefAuditorView";
}
