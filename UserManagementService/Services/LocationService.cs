using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UserManagementService.DTOs.Location;
using UserManagementService.Entities;
using UserManagementService.Repositories.Interface;
using UserManagementService.Services.Interface;

namespace UserManagementService.Services
{
    public class LocationService : ILocationService
    {
        private const string DefaultCountry = "India";
        private readonly ILocationRepository _locationRepository;

        public LocationService(ILocationRepository locationRepository)
        {
            _locationRepository = locationRepository;
        }

        public async Task<LocationHierarchyDto?> GetStateHierarchyAsync(string stateCode)
        {
            if (string.IsNullOrWhiteSpace(stateCode))
            {
                throw new ArgumentException("State code must be provided.", nameof(stateCode));
            }

            var flattenedRows = (await _locationRepository.GetHierarchyByStateCodeAsync(stateCode)).ToList();

            if (!flattenedRows.Any())
            {
                return null;
            }

            var firstRow = flattenedRows[0];

            var hierarchy = new LocationHierarchyDto
            {
                StateId = firstRow.StateId,
                StateCode = firstRow.StateCode,
                StateName = firstRow.StateName,
                CountryName = DefaultCountry
            };

            var districtLookup = new Dictionary<long, LocationDistrictDto>();
            var tehsilLookup = new Dictionary<long, LocationTehsilDto>();

            foreach (var row in flattenedRows)
            {
                if (row.DistrictId is null || string.IsNullOrWhiteSpace(row.DistrictName))
                {
                    continue;
                }

                if (!districtLookup.TryGetValue(row.DistrictId.Value, out var district))
                {
                    district = new LocationDistrictDto
                    {
                        Id = BuildIdentifier(row.DistrictName, row.DistrictCode, "district"),
                        Name = row.DistrictName
                    };

                    districtLookup[row.DistrictId.Value] = district;
                    hierarchy.Districts.Add(district);
                }

                if (row.TehsilId is null || string.IsNullOrWhiteSpace(row.TehsilName))
                {
                    continue;
                }

                if (!tehsilLookup.TryGetValue(row.TehsilId.Value, out var tehsil))
                {
                    tehsil = new LocationTehsilDto
                    {
                        Id = BuildIdentifier(row.TehsilName, row.TehsilCode, "tehsil"),
                        Name = row.TehsilName
                    };

                    tehsilLookup[row.TehsilId.Value] = tehsil;
                    district.Tehsils.Add(tehsil);
                }

                if (row.CircleId is null || string.IsNullOrWhiteSpace(row.CircleName))
                {
                    continue;
                }

                var circleId = BuildIdentifier(row.CircleName, row.CircleCode, "circle");
                if (tehsil.Circles.Any(c => c.Id == circleId))
                {
                    continue;
                }

                tehsil.Circles.Add(new LocationCircleDto
                {
                    Id = circleId,
                    Name = row.CircleName
                });
            }

            return hierarchy;
        }

        public async Task<IEnumerable<StateDto>> GetStatesAsync()
        {
            var states = await _locationRepository.GetStatesAsync();
            return states.Select(MapState);
        }

        public async Task<StateDto?> GetStateByIdAsync(long stateId)
        {
            var state = await _locationRepository.GetStateByIdAsync(stateId);
            return state == null ? null : MapState(state);
        }

        public async Task<StateDto> CreateStateAsync(StateUpsertRequest request)
        {
            var (stateCode, stateName) = ValidateStateRequest(request);

            var state = new StateMaster
            {
                StateCode = stateCode,
                StateName = stateName,
                IsActive = request.IsActive
            };

            state.StateId = await _locationRepository.CreateStateAsync(state);
            return MapState(state);
        }

        public async Task<StateDto?> UpdateStateAsync(long stateId, StateUpsertRequest request)
        {
            var existing = await _locationRepository.GetStateByIdAsync(stateId);
            if (existing == null)
            {
                return null;
            }

            var (stateCode, stateName) = ValidateStateRequest(request);

            existing.StateCode = stateCode;
            existing.StateName = stateName;
            existing.IsActive = request.IsActive;

            await _locationRepository.UpdateStateAsync(existing);
            return MapState(existing);
        }

        public async Task<bool> DeleteStateAsync(long stateId)
        {
            var existing = await _locationRepository.GetStateByIdAsync(stateId);
            if (existing == null)
            {
                return false;
            }

            await _locationRepository.DeleteStateAsync(stateId);
            return true;
        }

        public async Task<IEnumerable<DistrictDto>> GetDistrictsByStateAsync(long stateId)
        {
            await EnsureStateExists(stateId);
            var districts = await _locationRepository.GetDistrictsByStateAsync(stateId);
            return districts.Select(MapDistrict);
        }

        public async Task<DistrictDto> CreateDistrictAsync(long stateId, DistrictUpsertRequest request)
        {
            await EnsureStateExists(stateId);
            var district = new DistrictMaster
            {
                StateId = stateId,
                DistrictCode = ValidatePositiveCode(request.DistrictCode, nameof(request.DistrictCode)),
                DistrictName = NormalizeRequired(request.DistrictName, nameof(request.DistrictName)),
                IsActive = request.IsActive
            };

            district.DistrictId = await _locationRepository.CreateDistrictAsync(district);
            return MapDistrict(district);
        }

        public async Task<DistrictDto?> UpdateDistrictAsync(long districtId, DistrictUpsertRequest request)
        {
            var existing = await _locationRepository.GetDistrictByIdAsync(districtId);
            if (existing == null)
            {
                return null;
            }

            existing.DistrictCode = ValidatePositiveCode(request.DistrictCode, nameof(request.DistrictCode));
            existing.DistrictName = NormalizeRequired(request.DistrictName, nameof(request.DistrictName));
            existing.IsActive = request.IsActive;

            await _locationRepository.UpdateDistrictAsync(existing);
            return MapDistrict(existing);
        }

        public async Task<bool> DeleteDistrictAsync(long districtId)
        {
            var existing = await _locationRepository.GetDistrictByIdAsync(districtId);
            if (existing == null)
            {
                return false;
            }

            await _locationRepository.DeleteDistrictAsync(districtId);
            return true;
        }

        public async Task<IEnumerable<TehsilDto>> GetTehsilsByDistrictAsync(long districtId)
        {
            await EnsureDistrictExists(districtId);
            var tehsils = await _locationRepository.GetTehsilsByDistrictAsync(districtId);
            return tehsils.Select(MapTehsil);
        }

        public async Task<TehsilDto> CreateTehsilAsync(long districtId, TehsilUpsertRequest request)
        {
            await EnsureDistrictExists(districtId);
            var tehsil = new TehsilMaster
            {
                DistrictId = districtId,
                TehsilCode = ValidatePositiveCode(request.TehsilCode, nameof(request.TehsilCode)),
                TehsilName = NormalizeRequired(request.TehsilName, nameof(request.TehsilName)),
                IsActive = request.IsActive
            };

            tehsil.TehsilId = await _locationRepository.CreateTehsilAsync(tehsil);
            return MapTehsil(tehsil);
        }

        public async Task<TehsilDto?> UpdateTehsilAsync(long tehsilId, TehsilUpsertRequest request)
        {
            var existing = await _locationRepository.GetTehsilByIdAsync(tehsilId);
            if (existing == null)
            {
                return null;
            }

            existing.TehsilCode = ValidatePositiveCode(request.TehsilCode, nameof(request.TehsilCode));
            existing.TehsilName = NormalizeRequired(request.TehsilName, nameof(request.TehsilName));
            existing.IsActive = request.IsActive;

            await _locationRepository.UpdateTehsilAsync(existing);
            return MapTehsil(existing);
        }

        public async Task<bool> DeleteTehsilAsync(long tehsilId)
        {
            var existing = await _locationRepository.GetTehsilByIdAsync(tehsilId);
            if (existing == null)
            {
                return false;
            }

            await _locationRepository.DeleteTehsilAsync(tehsilId);
            return true;
        }

        public async Task<IEnumerable<CircleDto>> GetCirclesByTehsilAsync(long tehsilId)
        {
            await EnsureTehsilExists(tehsilId);
            var circles = await _locationRepository.GetCirclesByTehsilAsync(tehsilId);
            return circles.Select(MapCircle);
        }

        public async Task<CircleDto> CreateCircleAsync(long tehsilId, CircleUpsertRequest request)
        {
            await EnsureTehsilExists(tehsilId);
            var circle = new CircleMaster
            {
                TehsilId = tehsilId,
                CircleCode = NormalizeRequired(request.CircleCode, nameof(request.CircleCode)).ToLowerInvariant(),
                CircleName = NormalizeRequired(request.CircleName, nameof(request.CircleName)),
                IsActive = request.IsActive
            };

            circle.CircleId = await _locationRepository.CreateCircleAsync(circle);
            return MapCircle(circle);
        }

        public async Task<CircleDto?> UpdateCircleAsync(long circleId, CircleUpsertRequest request)
        {
            var existing = await _locationRepository.GetCircleByIdAsync(circleId);
            if (existing == null)
            {
                return null;
            }

            existing.CircleCode = NormalizeRequired(request.CircleCode, nameof(request.CircleCode)).ToLowerInvariant();
            existing.CircleName = NormalizeRequired(request.CircleName, nameof(request.CircleName));
            existing.IsActive = request.IsActive;

            await _locationRepository.UpdateCircleAsync(existing);
            return MapCircle(existing);
        }

        public async Task<bool> DeleteCircleAsync(long circleId)
        {
            var existing = await _locationRepository.GetCircleByIdAsync(circleId);
            if (existing == null)
            {
                return false;
            }

            await _locationRepository.DeleteCircleAsync(circleId);
            return true;
        }

        private static string BuildIdentifier(string? source, object? fallbackCode, string prefix)
        {
            if (!string.IsNullOrWhiteSpace(source))
            {
                var slug = Regex.Replace(source.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-")
                                 .Trim('-');
                if (!string.IsNullOrWhiteSpace(slug))
                {
                    return slug;
                }
            }

            if (fallbackCode != null)
            {
                return $"{prefix}-{fallbackCode}".ToLowerInvariant();
            }

            return $"{prefix}-{Guid.NewGuid():N}".ToLowerInvariant();
        }

        private static (string stateCode, string stateName) ValidateStateRequest(StateUpsertRequest request)
        {
            var stateCode = NormalizeRequired(request.StateCode, nameof(request.StateCode)).ToUpperInvariant();
            var stateName = NormalizeRequired(request.StateName, nameof(request.StateName));
            return (stateCode, stateName);
        }

        private static string NormalizeRequired(string? value, string fieldName)
        {
            var normalized = value?.Trim();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw new ArgumentException($"{fieldName} must be provided.", fieldName);
            }

            return normalized;
        }

        private static int ValidatePositiveCode(int code, string fieldName)
        {
            if (code <= 0)
            {
                throw new ArgumentException($"{fieldName} must be greater than zero.", fieldName);
            }

            return code;
        }

        private static StateDto MapState(StateMaster state) => new()
        {
            StateId = state.StateId,
            StateCode = state.StateCode,
            StateName = state.StateName,
            IsActive = state.IsActive
        };

        private static DistrictDto MapDistrict(DistrictMaster district) => new()
        {
            DistrictId = district.DistrictId,
            StateId = district.StateId,
            DistrictCode = district.DistrictCode,
            DistrictName = district.DistrictName,
            IsActive = district.IsActive
        };

        private static TehsilDto MapTehsil(TehsilMaster tehsil) => new()
        {
            TehsilId = tehsil.TehsilId,
            DistrictId = tehsil.DistrictId,
            TehsilCode = tehsil.TehsilCode,
            TehsilName = tehsil.TehsilName,
            IsActive = tehsil.IsActive
        };

        private static CircleDto MapCircle(CircleMaster circle) => new()
        {
            CircleId = circle.CircleId,
            TehsilId = circle.TehsilId,
            CircleCode = circle.CircleCode,
            CircleName = circle.CircleName,
            IsActive = circle.IsActive
        };

        private async Task<StateMaster> EnsureStateExists(long stateId)
        {
            var state = await _locationRepository.GetStateByIdAsync(stateId);
            if (state == null)
            {
                throw new KeyNotFoundException($"State with id '{stateId}' was not found.");
            }

            return state;
        }

        private async Task<DistrictMaster> EnsureDistrictExists(long districtId)
        {
            var district = await _locationRepository.GetDistrictByIdAsync(districtId);
            if (district == null)
            {
                throw new KeyNotFoundException($"District with id '{districtId}' was not found.");
            }

            return district;
        }

        private async Task<TehsilMaster> EnsureTehsilExists(long tehsilId)
        {
            var tehsil = await _locationRepository.GetTehsilByIdAsync(tehsilId);
            if (tehsil == null)
            {
                throw new KeyNotFoundException($"Tehsil with id '{tehsilId}' was not found.");
            }

            return tehsil;
        }
    }
}
