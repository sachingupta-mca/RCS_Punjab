using System.Collections.Generic;

namespace UserManagementService.DTOs.Location
{
    // ── Existing flat hierarchy (State → District → Block) ─────────────────
    public class LocationHierarchyDto
    {
        public long StateId { get; set; }
        public string StateCode { get; set; } = string.Empty;
        public string StateName { get; set; } = string.Empty;
        public string CountryName { get; set; } = "India";
        public IList<LocationDistrictDto> Districts { get; set; } = new List<LocationDistrictDto>();
    }

    public class LocationDistrictDto
    {
        public string? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public IList<LocationBlockDto> Blocks { get; set; } = new List<LocationBlockDto>();
    }

    public class LocationBlockDto
    {
        public string? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public IList<LocationCircleDto> Circles { get; set; } = new List<LocationCircleDto>();
    }

    public class LocationCircleDto
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    // ── Full hierarchy (State → Division → District → Block → Circle) ───────
    public class FullLocationHierarchyDto
    {
        public int StateCode { get; set; }
        public string StateName { get; set; } = string.Empty;
        public string CountryName { get; set; } = "India";
        public IList<FullDivisionDto> Divisions { get; set; } = new List<FullDivisionDto>();
        public IList<FullDistrictDto> Districts { get; set; } = new List<FullDistrictDto>();
        public IList<FullBlockDto> Blocks { get; set; } = new List<FullBlockDto>();
    }

    public class FullDivisionDto
    {
        public long Id { get; set; }
        public int DivisionCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? HindiName { get; set; }
        public bool IsActive { get; set; }
        public IList<FullDistrictDto> Districts { get; set; } = new List<FullDistrictDto>();
    }

    public class FullDistrictDto
    {
        public long DistrictId { get; set; }
        public int DistrictCode { get; set; }
        public string DistrictName { get; set; } = string.Empty;
        public int DivisionCode { get; set; }
        public bool IsActive { get; set; }
        public IList<FullBlockDto> Blocks { get; set; } = new List<FullBlockDto>();
    }

    public class FullBlockDto
    {
        public long BlockId { get; set; }
        public int BlockCode { get; set; }
        public string BlockName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public IList<LocationCircleDto> Circles { get; set; } = new List<LocationCircleDto>();
    }
}
