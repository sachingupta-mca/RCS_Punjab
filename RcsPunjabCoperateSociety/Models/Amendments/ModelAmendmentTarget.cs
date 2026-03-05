namespace Models.Amendments
{
    public class ModelAmendmentTarget
    {
        public Guid TargetId { get; set; }
        public Guid ModelAmendmentId { get; set; }
        public Guid SocietyId { get; set; }
        public DateTime NotifiedAt { get; set; }
    }
}
