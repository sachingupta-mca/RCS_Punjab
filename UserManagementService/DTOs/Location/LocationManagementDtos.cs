namespace UserManagementService.DTOs.Location
{
    public class StateDto
    {
        public long StateId { get; set; }
        public string StateCode { get; set; } = string.Empty;
        public string StateName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class StateUpsertRequest
    {
        public string StateCode { get; set; } = string.Empty;
        public string StateName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class DistrictDto
    {
        public long DistrictId { get; set; }
        public long StateId { get; set; }
        public int DistrictCode { get; set; }
        public string DistrictName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class DistrictUpsertRequest
    {
        public int DistrictCode { get; set; }
        public string DistrictName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class BlockDto
    {
        public long BlockId { get; set; }
        public long DistrictId { get; set; }
        public int BlockCode { get; set; }
        public string BlockName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class BlockUpsertRequest
    {
        public int BlockCode { get; set; }
        public string BlockName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

}
