using System.Text.Json;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class AuditFinancialsUpdateDto
    {
        public Guid AuditId { get; set; }
        public decimal? NetProfit { get; set; }
        public decimal? CashBalance { get; set; }
        public decimal? PreviousLosses { get; set; }
        public bool? AreTheyNonEarning { get; set; }
        public decimal? FertilizerAccount { get; set; }
        public decimal? StockFertilizerBalance { get; set; }
        public decimal? AdvancesOutstanding { get; set; }
        public decimal? CashCreditFertilizerBalance { get; set; }
        public decimal? SalesDuringAuditPeriod { get; set; }
        public decimal? CashCreditFertilizerReturn { get; set; }
        public decimal? InterestPaidFertilizer { get; set; }
        public decimal? GrossProfitFertilizer { get; set; }
        public decimal? ExpensesFertilizerLabor { get; set; }
        public decimal? DifferenceParaAmt { get; set; }
    }

    public class AuditLoansUpdateDto
    {
        public Guid AuditId { get; set; }
        public decimal? ShortTerm { get; set; }
        public decimal? CattleFeed { get; set; }
        public decimal? Ec { get; set; }
        public decimal? Mt { get; set; }
        public decimal? CbLoanPayable { get; set; }
        public decimal? MembersLoanReceivable { get; set; }
        public decimal? InterestPaidLoan { get; set; }
        public decimal? RecoveryInterestLoan { get; set; }
        public decimal? BadDebts { get; set; }
    }

    public class AuditChecklistUpdateDto
    {
        public Guid AuditId { get; set; }
        public bool? VerifiedAccountsList { get; set; }
        public bool? InterestCheckedList { get; set; }
        public bool? RecoverableLoansList { get; set; }
        public bool? RecoverableInterestList { get; set; }
    }

    public class AuditGeneralUpdateDto
    {
        public Guid AuditId { get; set; }
        public string? PhysicalVerification { get; set; }
        public bool? SchemeRuralWorldBank { get; set; }
        public string? OutstandingMarginalMoney { get; set; }
        public decimal? OutstandingCashCreditEc { get; set; }
        public decimal? ClosingStockEc { get; set; }
        public bool? IsSocietyInLoss { get; set; }
        public string? LossReasons { get; set; }
        public bool? IsSocietyInProfit { get; set; }
        public string? OtherRemarks { get; set; }
    }

    public class AuditQuestionnaireUpdateDto
    {
        public Guid AuditId { get; set; }        
        public List<AuditSocietyQuestionnaireDto> Questions { get; set; } = new();
    }

}
