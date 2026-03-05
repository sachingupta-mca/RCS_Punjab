namespace RcsPunjabCoperateSociety.Helpers.SocietyAmendment
{
    public enum AmendmentStatus
    {
        Draft,
        Submitted,
        Returned,
        Approved,
        Rejected
    }

    public static class AmendmentStatusExtensions
    {
        public static string ToDbString(this AmendmentStatus status)
        {
            return status switch
            {
                AmendmentStatus.Draft => "DRAFT",
                AmendmentStatus.Submitted => "SUBMITTED",
                AmendmentStatus.Returned => "RETURNED",
                AmendmentStatus.Approved => "APPROVED",
                AmendmentStatus.Rejected => "REJECTED",
                _ => throw new ArgumentException($"Unknown status: {status}")
            };
        }

        public static AmendmentStatus FromDbString(string dbValue)
        {
            return dbValue?.ToUpperInvariant() switch
            {
                "DRAFT" => AmendmentStatus.Draft,
                "SUBMITTED" => AmendmentStatus.Submitted,
                "RETURNED" => AmendmentStatus.Returned,
                "APPROVED" => AmendmentStatus.Approved,
                "REJECTED" => AmendmentStatus.Rejected,
                _ => throw new ArgumentException($"Unknown status value: {dbValue}")
            };
        }
    }
}
