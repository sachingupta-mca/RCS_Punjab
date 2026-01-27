namespace RcsPunjabCoperateSociety.Permissions
{
    public static class ApplicationPermissions
    {
        public const string ManageApplications = "Permissions.Applications.Manage";
        public const string ReviewApplications = "Permissions.Applications.Review";
        public const string ViewApplications = "Permissions.Applications.View";
        public const string RegistrationIssueCertificate = "actions:issue_certificate";
        public const string RegistrationDeleteDraft = "actions:delete_draft";

        // Amendment Permissions - Society
        public const string AmendmentSocietySave = "amendment:society:save";
        public const string AmendmentSocietyView = "amendment:society:view";

        // Amendment Permissions - AR
        public const string AmendmentArView = "amendment:ar:view";
        public const string AmendmentArApprove = "amendment:ar:approve";
        public const string AmendmentArReject = "amendment:ar:reject";
        public const string AmendmentArReturn = "amendment:ar:return";
    }
}