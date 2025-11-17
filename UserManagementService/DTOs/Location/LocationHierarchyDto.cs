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
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public IList<LocationTehsilDto> Tehsils { get; set; } = new List<LocationTehsilDto>();
    }

    public class LocationTehsilDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public IList<LocationCircleDto> Circles { get; set; } = new List<LocationCircleDto>();
    }

    public class LocationCircleDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
