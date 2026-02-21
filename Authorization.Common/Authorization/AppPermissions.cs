namespace Authorization.Common.Authorization;

public static class AppPermissions
{
    //Dashboard Permissions UI
    public const string WorkspaceDashboard = "workspace:dashboard";
    public const string WorksCenterViewAllModulesData = "workscenter:view_all_modules_data";

    // Sidebar permissions
    // public const string SidebarRegistration = "sidebar:registration";
    // public const string SidebarAuditOfCooperativeSocieties = "sidebar:audit_of_cooperative_societies";
    // public const string SidebarSettlementOfDisputes = "sidebar:settlement_of_disputes";
    // public const string SidebarAppeals = "sidebar:appeals";
    // public const string SidebarInspections = "sidebar:inspections";
    // public const string SidebarElections = "sidebar:elections";
    // public const string SidebarComplaintsGrievances = "sidebar:complaints_grievances";
    // public const string SidebarAnnualReturn = "sidebar:annual_return";
    // public const string SidebarAmendment = "sidebar:amendment";
    // public const string SidebarLiquidation = "sidebar:liquidation";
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
    public const string RolePermissionAssign = "rolepermission:assign";
    public const string RolePermissionAssignBulk = "rolepermission:assign_bulk";
    public const string RolePermissionRemove = "rolepermission:remove";
    public const string RolePermissionRemoveBulk = "rolepermission:remove_bulk";
    public const string RolePermissionViewForRole = "rolepermission:view_for_role";
    public const string RolePermissionViewForUser = "rolepermission:view_for_user";

    public const string UserManagementManagePermissions = "usermanagement:manage_permissions";
    public const string UserManagementViewPermissions = "usermanagement:view_permissions";
    public const string UserManagementManageSessions = "usermanagement:manage_sessions";
    public const string AuthUpdateProfile = "auth:update_profile";
    public const string AuthPasswordReset = "auth:password_reset";
    public const string AuthMobileReset = "auth:mobile_reset";
    public const string AuthEmailReset = "auth:email_reset";
    public const string AuditViewDbLogs = "audit:view_db_logs";
    public const string AuditViewLogFiles = "audit:view_log_files";
    public const string AuditViewLogFileContent = "audit:view_log_file_content";
    public const string UserManagementViewNotifications = "usermanagement:view_notifications";
    public const string UserManagementManageEmailNotifications = "usermanagement:manage_email_notifications";
    public const string UserManagementManageSmsNotifications = "usermanagement:manage_sms_notifications";

    // Location permissions
    public const string LocationCreateState = "location:create_state";
    public const string LocationUpdateState = "location:update_state";
    public const string LocationDeleteState = "location:delete_state";
    public const string LocationCreateDistrict = "location:create_district";
    public const string LocationUpdateDistrict = "location:update_district";
    public const string LocationDeleteDistrict = "location:delete_district";
    public const string LocationViewBlocks = "location:view_blocks";
    public const string LocationCreateBlock = "location:create_block";
    public const string LocationUpdateBlock = "location:update_block";
    public const string LocationDeleteBlock = "location:delete_block";

    // User permissions
    public const string UserViewByMobile = "user:view_by_mobile";
    public const string UserViewByEmail = "user:view_by_email";
    public const string UserViewUnderScope = "user:view_under_scope";
    public const string UserViewUnderScopeById = "user:view_under_scope_by_id";
    public const string UserViewUnderScopeByName = "user:view_under_scope_by_name";
    public const string UserViewAll = "user:view_all";
    public const string UserViewById = "user:view_by_id";
    public const string UserViewByName = "user:view_by_name";
    public const string UserCreate = "user:create";
    public const string UserResetPassword = "user:reset_password";
    public const string UserUpdate = "user:update";
    public const string UserDeactivate = "user:deactivate";
    public const string UserActivate = "user:activate";
    public const string UserDelete = "user:delete";

    // User role permissions
    public const string UserRoleAssign = "userrole:assign";
    public const string UserRoleRemove = "userrole:remove";
    public const string UserRoleViewForUser = "userrole:view_for_user";
    public const string UserRoleViewAssignableUsers = "userrole:view_assignable_users";

    // Role permissions
    public const string RoleCreate = "role:create";
    public const string RoleViewAll = "role:view_all";
    public const string RoleViewById = "role:view_by_id";
    public const string RoleUpdate = "role:update";
    public const string RoleDelete = "role:delete";

    // Approvals inbox permissions
    public const string ApprovalsInboxViewAll                  = "approvals_inbox:view_all";
    public const string ApprovalsInboxViewNewSubmissions       = "approvals_inbox:view_new_submissions";
    public const string ApprovalsInboxViewResubmitSubmissions  = "approvals_inbox:view_resubmit_submissions";
    public const string ApprovalsInboxViewAccountVerification  = "approvals_inbox:view_account_verification";
    public const string ApprovalsInboxViewDrReview             = "approvals_inbox:view_dr_review";
    public const string ApprovalsInboxViewArReview             = "approvals_inbox:view_ar_review";
    public const string ApprovalsInboxViewInspectorFieldWork   = "approvals_inbox:view_inspector_field_work";
    public const string ApprovalsInboxViewPendingApproval      = "approvals_inbox:view_pending_approval";
    public const string ApprovalsInboxViewPendingDrApproval    = "approvals_inbox:view_dr_pending_approval";
    public const string ApprovalsInboxViewPendingArApproval    = "approvals_inbox:view_ar_pending_approval";
    public const string ApprovalsInboxViewApprovedPendingSigning = "approvals_inbox:view_approved_pending_signing";

    // Workflow action groups (status-based)
    public const string WorkflowActionsSubmittedNew = "actions:submitted_new";
    public const string WorkflowActionsSubmittedResubmit = "actions:submitted_resubmit";
    public const string WorkflowActionsReturnedApplicant = "actions:returned_applicant";
    public const string WorkflowActionsPendingAccountVerify = "actions:pending_account_verify";
    public const string WorkflowActionsPendingDrReview = "actions:pending_dr_review";
    public const string WorkflowActionsPendingArReview = "actions:pending_ar_review";
    public const string WorkflowActionsPendingInspectorVerify = "actions:pending_inspector_verify";
    public const string WorkflowActionsPendingArApproval = "actions:pending_ar_approval";
    public const string WorkflowActionsPendingDrApproval = "actions:pending_dr_approval";
    public const string WorkflowActionsApprovedPendingSigning = "actions:approved_pending_signing";
    public const string WorkflowActionsRejected = "actions:rejected";

    // Module 1 : Registration
    // public const string RegistrationUpdate = "registration:update";
    // public const string RegistrationDelete = "registration:delete";
    // public const string RegistrationSaveSocietyContactDetails = "registration:save_society_contact_details";
    // public const string RegistrationUpdateSocietyContactDetails = "registration:update_society_contact_details";
    // public const string RegistrationSaveMembers = "registration:save_members";
    // public const string RegistrationSaveDocumentsAndFees = "registration:save_documents_and_fees";
    // public const string RegistrationSubmitApplication = "registration:submit_application";
    // public const string RegistrationViewById = "registration:view_by_id";
    // public const string RegistrationViewByApplicant = "registration:view_by_applicant";
    // public const string RegistrationDeleteDraft = "actions:delete_draft";
    // public const string ManageApplications = "Permissions.Applications.Manage";
    // public const string ReviewApplications = "Permissions.Applications.Review";
    // public const string ViewApplications = "Permissions.Applications.View";
    // public const string RegistrationIssueCertificate = "actions:issue_certificate";

    // Amendment Permissions - Society
    // public const string AmendmentSocietySave = "amendment:society:save";
    // public const string AmendmentSocietyView = "amendment:society:view";

    // Amendment Permissions - AR
    // public const string AmendmentArView = "amendment:ar:view";
    // public const string AmendmentArApprove = "amendment:ar:approve";
    // public const string AmendmentArReject = "amendment:ar:reject";
    // public const string AmendmentArReturn = "amendment:ar:return";

    // Module 2 : Audit
    // public const string SidebarAuditCalendar = "sidebar:audit_calendar";
    // public const string SidebarAuditReports = "sidebar:audit_reports";
    // public const string SidebarParaRemoval = "sidebar:para_removal";
    // public const string SidebarAuditFees = "sidebar:audit_fees";
    // public const string SidebarComplianceCommittees = "sidebar:compliance_committees";

    // Module 3 : Disputes
    // public const string DisputeUpdate = "dispute:update";
    // public const string DisputeDelete = "dispute:delete";
    // public const string DisputeView = "dispute:view";
    // public const string DisputeSubmit = "dispute:submit";
    // public const string DisputeReturn = "dispute:return";
    // public const string DisputeApprove = "dispute:approve";
    // public const string DisputeReject = "dispute:reject";
    // public const string DisputeViewById = "dispute:view_by_id";
    // public const string DisputeViewByApplicant = "dispute:view_by_applicant";
    // public const string DisputeViewDashboard = "dispute:view_dashboard";

    
    // Dispute Monitoring - Court Level Access
    // public const string DisputeAccessCourtAr = "dispute:access:court_ar";
    // public const string DisputeAccessCourtJr = "dispute:access:court_jr";
    // public const string DisputeAccessCourtDr = "dispute:access:court_dr";
    // public const string DisputeAccessCourtRcs = "dispute:access:court_rcs";
    // public const string DisputeAccessCourtAcs = "dispute:access:court_acs";

    // Module 4 : Appeals

    // Module 5 : Inspection of Records

    // Module 6 : Elections

    // Module 7 : Complaints / Grievances

    // Module 8 : Annual Return Filing
    // Society User Actions
    // public const string AnnualReturnSubmit = "annual_return:society:submit";
    // public const string AnnualReturnResubmit = "annual_return:society:resubmit";
    // public const string AnnualReturnView = "annual_return:society:view";
    // // Dealing Hand Actions
    // public const string AnnualReturnForwardAr = "annual_return:dh:process";       // Maps to 'annual_return:dh:process'
    // public const string AnnualReturnReturnToSociety = "annual_return:dh:return"; // Maps to 'annual_return:dh:return'
    // // Assistant Registrar Actions
    // public const string AnnualReturnApprove = "annual_return:ar:approve";        // Maps to 'annual_return:ar:approve'
    // public const string AnnualReturnReturnToDh = "annual_return:ar:return";      // Maps to 'annual_return:ar:return'


    // Module 9 : Amendments of Bye-Laws

    // Module 9 : Amendments of Bye-Laws
    // public const string AmendmentSubmit = "amendment:submit";
    // public const string AmendmentResubmit = "amendment:resubmit";
    // public const string AmendmentReturn = "amendment:return";
    // public const string AmendmentApprove = "amendment:approve";
    // public const string AmendmentReject = "amendment:reject";

    // Amendments of Bye-Laws (Registrar Initiated / Model Amendments)
    // public const string AmendmentCreate = "amendment:create";
    // public const string AmendmentView   = "amendment:view";
    // public const string ModelAmendmentCreate = "model_amendment:create";
    // public const string ModelAmendmentView = "model_amendment:view";

    // Module 10 : Liquidation

    // Elections / Liquidation special actors

    // Administration & configuration
    public const string ManageBusinessConfiguration = "manage:business_configuration";
    public const string ManageSystemSecurity = "manage:system_security";
    public const string ManageReports = "manage:reports";
    public const string ViewSystemWideData = "view_system_wide_data";

    // Audit Calendar Management

    //Calendar Management
    // public const string AuditCalendarActionDraft = "actions:audit_calendar_draft";
    // public const string AuditCalendarActionSubmit = "actions:audit_calendar_submit";
    // public const string AuditCalendarActionReturn = "actions:audit_calendar_return";
    // public const string AuditCalendarActionForwardToAO = "actions:audit_calendar_forward_to_ao";
    // public const string AuditCalendarActionApproval = "actions:audit_calendar_approval";

    // public const string AuditCalendarCreate = "AuditCalendar:Create";
    // public const string AuditCalendarUpdate = "AuditCalendar:Update";
    // public const string AuditCalendarInspectorView = "AuditCalendar:InspectorView";
    // public const string AuditCalendarDelete = "AuditCalendar:Delete";
    // public const string AuditCalendarSrAuditorStatusUpdate = "AuditCalendar:SrAuditorStatusUpdate";
    // public const string AuditCalendarAuditOfficerStatusUpdate = "AuditCalendar:AuditOfficerStatusUpdate";
    // public const string AuditCalendarAuditOfficerReportUpdate = "AuditCalendar:AuditOfficerReportUpdate";
    // public const string AuditCalendarSrAuditorReportUpdate = "AuditCalendar:SrAuditorReportUpdate";

    // public const string AuditReportActionDraft = "actions:audit_report_draft";
    // public const string AuditReportActionSubmit = "actions:audit_report_submit";
    // public const string AuditReportActionReturn = "actions:audit_report_return";
    // public const string AuditReportActionForwardToAR = "actions:audit_report_forward_to_ar";
    // public const string AuditReportActionApproval = "actions:audit_report_approval";

    // Audit Report Verification Management
    // public const string AuditReportAuditOfficerStatusUpdate = "AuditReport:AuditOfficerStatusUpdate";
    // public const string AuditReportSrAuditorStatusUpdate = "AuditReport:SrAuditorStatusUpdate";
    // public const string AuditReportChiefAuditorStatusUpdate = "AuditReport:ChiefAuditorStatusUpdate";
    // public const string AuditReportSrAuditorView = "AuditReport:SrAuditorView ";
    // public const string AuditReportAuditOfficerView = "AuditReport:AuditOfficerView";
    // public const string AuditReportChiefAuditorView = "AuditReport:ChiefAuditorView";
}
