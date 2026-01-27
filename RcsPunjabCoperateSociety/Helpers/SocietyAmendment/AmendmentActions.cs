namespace RcsPunjabCoperateSociety.Helpers.SocietyAmendment
{
    public enum AmendmentAction
    {
        Save,
        Submit,
        Resubmit,
        Return,
        Approve,
        Reject
    }

    public static class AmendmentActionExtensions
    {
        public static string ToDbString(this AmendmentAction action)
        {
            return action switch
            {
                AmendmentAction.Save => "SAVE",
                AmendmentAction.Submit => "AMEND_SUBMIT",
                AmendmentAction.Resubmit => "AMEND_RESUBMIT",
                AmendmentAction.Return => "AMEND_RETURN",
                AmendmentAction.Approve => "AMEND_APPROVE",
                AmendmentAction.Reject => "AMEND_REJECT",
                _ => throw new ArgumentException($"Unknown action: {action}")
            };
        }

        public static AmendmentAction FromDbString(string dbValue)
        {
            return dbValue?.ToUpperInvariant() switch
            {
                "SAVE" => AmendmentAction.Save,
                "AMEND_SUBMIT" => AmendmentAction.Submit,
                "AMEND_RESUBMIT" => AmendmentAction.Resubmit,
                "AMEND_RETURN" => AmendmentAction.Return,
                "AMEND_APPROVE" => AmendmentAction.Approve,
                "AMEND_REJECT" => AmendmentAction.Reject,
                _ => throw new ArgumentException($"Unknown action value: {dbValue}")
            };
        }
    }
}
