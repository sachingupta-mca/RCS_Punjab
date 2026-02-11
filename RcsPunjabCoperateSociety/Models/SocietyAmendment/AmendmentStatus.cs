namespace RcsPunjabCoperateSociety.Models.SocietyAmendment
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
                AmendmentStatus.Returned => "RETURNED_SOCIETY",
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
                "RETURNED_SOCIETY" => AmendmentStatus.Returned,
                "RETURNED" => AmendmentStatus.Returned, // Backwards compatibility
                "APPROVED" => AmendmentStatus.Approved,
                "REJECTED" => AmendmentStatus.Rejected,
                _ => throw new ArgumentException($"Unknown status value: {dbValue}")
            };
        }
    }
}
