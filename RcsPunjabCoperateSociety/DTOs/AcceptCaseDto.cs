namespace RcsPunjabCoperateSociety.DTOs
{
    public class AcceptCaseDto
    {
        public DateTime FirstHearingDate { get; set; }
        public TimeSpan? FirstHearingTime { get; set; }
        public bool GenerateSummons { get; set; } = true;
    }
}
