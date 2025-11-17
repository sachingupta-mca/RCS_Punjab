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

    public class TehsilDto
    {
        public long TehsilId { get; set; }
        public long DistrictId { get; set; }
        public int TehsilCode { get; set; }
        public string TehsilName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class TehsilUpsertRequest
    {
        public int TehsilCode { get; set; }
        public string TehsilName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public class CircleDto
    {
        public long CircleId { get; set; }
        public long TehsilId { get; set; }
        public string CircleCode { get; set; } = string.Empty;
        public string CircleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class CircleUpsertRequest
    {
        public string CircleCode { get; set; } = string.Empty;
        public string CircleName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
