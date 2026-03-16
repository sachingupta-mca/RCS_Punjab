using System.Text.Json;

namespace RcsPunjabCoperateSociety.DTOs
{
    public class UpdateAttendanceDto
    {
        public bool PetitionerAttended { get; set; }
        public bool RespondentAttended { get; set; }
        public JsonDocument? PartiesAttended { get; set; }
    }
}
