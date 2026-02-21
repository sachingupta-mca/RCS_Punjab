namespace UserManagementService.Entities
{
    public class UserLocationAssignment
    {
        public long Id { get; set; }
        public Guid UserId { get; set; }

        /// <summary>
        /// One of: "division" | "district" | "block" | "circle"
        /// </summary>
        public string LocationType { get; set; } = string.Empty;

        /// <summary>
        /// PK (id) of the corresponding master table row.
        /// </summary>
        public long LocationId { get; set; }
    }
}
