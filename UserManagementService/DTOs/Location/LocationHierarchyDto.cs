using System.Collections.Generic;

namespace UserManagementService.DTOs.Location
{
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
        public int? Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public IList<LocationBlockDto> Blocks { get; set; } = new List<LocationBlockDto>();
    }

    public class LocationBlockDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

    }


}
