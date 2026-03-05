namespace RcsPunjabCoperateSociety.Models
{
    public class AuditCalendarHistory
    {
        public Guid HistoryId { get; set; }
        public Guid CalendarId { get; set; }
        public string OldValuesJson { get; set; } = "{}";
        public string NewValuesJson { get; set; } = "{}";
        public string Action { get; set; } = default!; // CREATE, UPDATE, SUBMIT, FORWARD, APPROVE, REJECT, CHANGE_REQUEST, CHANGE_DECISION
        public Guid ActionById { get; set; }
        public DateTime ActionAt { get; set; }
        public string? Comments { get; set; }
    }
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }

        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }
}
