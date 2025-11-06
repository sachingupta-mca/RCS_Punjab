namespace Authorization.Common.Authorization;

public static class AppPermissions
{
    //user Management
    public const string ViewRoles = "view_roles";
    public const string ManageRoles = "manage_roles";
    public const string ViewPermissions = "view_permissions";
    public const string ManagePermissions = "manage_permissions";
    public const string ManageUserRoleMapping = "manage_user_role_mapping";
    public const string ViewUserRoleMapping = "view_user_role_mapping";
    public const string AssignPermissions = "assign_permissions";
    public const string ViewAuditLogs = "view_audit_logs";
    public const string ManageSessions = "manage_sessions";
    public const string ViewAllUsers = "view_all_users";
    public const string ViewLimitedUsers = "view_limited_users";
    public const string ViewNotifications = "view_notifications";
    public const string ManageNotifications = "manage_notifications";
    public const string ManageEmailNotifications = "manage_email_notifications";
    public const string ManageSmsNotifications = "manage_sms_notifications";
    public const string ManagePasswordReset = "manage_password_reset";
    public const string ManagePasswordResetOtp = "manage_password_reset_otp";

    //system Settings for Technical health; no business data
    public const string ManageSystemAdministratorNIC = "manage_system_administrator_nic";

    //Nodal Officers for Technical health; no business data
    public const string ManageNodalOfficers = "manage_nodal_officers";

    //Module 1 : Registration Permission for Roles[Applicant, Dealing Hand / Clerk, Account Officer, Inspector, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Registrar (RCS)]
    public const string ManageRegistration = "manage_registration";

    //Module 2 : Audit Permission for Roles[Dealing Hand / Clerk, Audit Inspector, Sr. Auditor , Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Chief Auditor/ Registrar (RCS)]
    public const string ManageAudit = "manage_audit";

    //Module 3 : Disputes Permission for Roles[Society User(Admin),Dealing Hand / Clerk,AssistantRegistrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Registrar (RCS)]
    public const string ManageDisputes = "manage_disputes";

    //Module 4 : Appeal Permission for Roles[Society User(Admin), Dealing Hand / Clerk, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Registrar (RCS)]
    public const string ManageAppeal = "manage_appeal";

    //Module 5 : Inspection of Records Permission for Roles[Dealing Hand / Clerk, Inspector, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Chief Auditor/ Registrar (RCS)]
    public const string ManageInspection = "manage_inspection";

    //Module 6 : Elections Permission for Roles[Society User(Admin)/ Returning Officer (RO)]
    public const string ManageElections = "manage_elections";

    //Module 7 : Complaints / Grievances Permission for Roles[Society User (Admin)/ Dealing Hand / Clerk, Inspector, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Chief Auditor/ Registrar (RCS)]
    public const string ManageComplaints = "manage_complaints";

    //Module 8 : Annual Return Filing Permission for Roles[Society User(Admin),Dealing Hand / Clerk, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Registrar (RCS)]
    public const string ManageAnnualReturn = "manage_annual_return";

    //Module 9 : Amendments of Bye-Laws Permission for Roles[Society User(Admin),Dealing Hand / Clerk, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Registrar (RCS)]
    public const string ManageAmendmentsByeLaws = "manage_amendments_bye_laws";

    //Module 10 : Liquidation Permission for Roles[Society User(Admin),Dealing Hand / Clerk, Assistant Registrar(AR)/ Deputy Registrar(DR)/ Joint Registrar(JR)/ Registrar (RCS)/ Liquidator]
    public const string ManageLiquidation = "manage_liquidation";
}
