using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UserManagementService.DTOs.Location;
using UserManagementService.DTOs.User;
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
            var blockLookup = new Dictionary<long, LocationBlockDto>();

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
                        Id = row.DistrictCode?.ToString(),
                        Name = row.DistrictName
                    };

                    districtLookup[row.DistrictId.Value] = district;
                    hierarchy.Districts.Add(district);
                }

                if (row.BlockId is null || string.IsNullOrWhiteSpace(row.BlockName))
                {
                    continue;
                }

                if (!blockLookup.TryGetValue(row.BlockId.Value, out var block))
                {
                    block = new LocationBlockDto
                    {
                        Id = row.BlockCode?.ToString(),
                        Name = row.BlockName
                    };

                    blockLookup[row.BlockId.Value] = block;
                    district.Blocks.Add(block);
                }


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

        public async Task<IEnumerable<BlockDto>> GetBlocksByDistrictAsync(long districtId)
        {
            await EnsureDistrictExists(districtId);
            var blocks = await _locationRepository.GetBlocksByDistrictAsync(districtId);
            return blocks.Select(MapBlock);
        }

        public async Task<BlockDto> CreateBlockAsync(long districtId, BlockUpsertRequest request)
        {
            await EnsureDistrictExists(districtId);
            var block = new BlockMaster
            {
                DistrictId = districtId,
                BlockCode = ValidatePositiveCode(request.BlockCode, nameof(request.BlockCode)),
                BlockName = NormalizeRequired(request.BlockName, nameof(request.BlockName)),
                IsActive = request.IsActive
            };

            block.BlockId = await _locationRepository.CreateBlockAsync(block);
            return MapBlock(block);
        }

        public async Task<BlockDto?> UpdateBlockAsync(long blockId, BlockUpsertRequest request)
        {
            var existing = await _locationRepository.GetBlockByIdAsync(blockId);
            if (existing == null)
            {
                return null;
            }

            existing.BlockCode = ValidatePositiveCode(request.BlockCode, nameof(request.BlockCode));
            existing.BlockName = NormalizeRequired(request.BlockName, nameof(request.BlockName));
            existing.IsActive = request.IsActive;

            await _locationRepository.UpdateBlockAsync(existing);
            return MapBlock(existing);
        }

        public async Task<bool> DeleteBlockAsync(long blockId)
        {
            var existing = await _locationRepository.GetBlockByIdAsync(blockId);
            if (existing == null)
            {
                return false;
            }

            await _locationRepository.DeleteBlockAsync(blockId);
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

        private static BlockDto MapBlock(BlockMaster block) => new()
        {
            BlockId = block.BlockId,
            DistrictId = block.DistrictId,
            BlockCode = block.BlockCode,
            BlockName = block.BlockName,
            IsActive = block.IsActive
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

        private async Task<BlockMaster> EnsureBlockExists(long blockId)
        {
            var block = await _locationRepository.GetBlockByIdAsync(blockId);
            if (block == null)
            {
                throw new KeyNotFoundException($"Block with id '{blockId}' was not found.");
            }

            return block;
        }

        // ── Division Methods ──────────────────────────────────────────────────

        public async Task<IEnumerable<FullDivisionDto>> GetDivisionsByStateCodeAsync(int stateCode)
        {
            var divisions = await _locationRepository.GetDivisionsByStateCodeAsync(stateCode);
            return divisions.Select(MapDivision);
        }

        public async Task<IEnumerable<FullDistrictDto>> GetDistrictsByDivisionAsync(long divisionId)
        {
            var districts = await _locationRepository.GetDistrictsByDivisionAsync(divisionId);
            return districts.Select(MapFullDistrict);
        }

        public async Task<FullDivisionDto?> GetDivisionByIdAsync(long divisionId)
        {
            var d = await _locationRepository.GetDivisionByIdAsync(divisionId);
            return d == null ? null : MapDivision(d);
        }

        public async Task<FullDivisionDto> CreateDivisionAsync(DivisionUpsertRequest request)
        {
            var division = new DivisionMaster
            {
                StateCode    = request.StateCode,
                DivisionCode = request.DivisionCode,
                Name         = NormalizeRequired(request.Name, nameof(request.Name)),
                HindiName    = request.HindiName?.Trim(),
                IsActive     = request.IsActive
            };
            division.Id = await _locationRepository.CreateDivisionAsync(division);
            return MapDivision(division);
        }

        public async Task<FullDivisionDto?> UpdateDivisionAsync(long divisionId, DivisionUpsertRequest request)
        {
            var existing = await _locationRepository.GetDivisionByIdAsync(divisionId);
            if (existing == null) return null;

            existing.StateCode    = request.StateCode;
            existing.DivisionCode = request.DivisionCode;
            existing.Name         = NormalizeRequired(request.Name, nameof(request.Name));
            existing.HindiName    = request.HindiName?.Trim();
            existing.IsActive     = request.IsActive;

            await _locationRepository.UpdateDivisionAsync(existing);
            return MapDivision(existing);
        }

        public async Task<bool> DeleteDivisionAsync(long divisionId)
        {
            var existing = await _locationRepository.GetDivisionByIdAsync(divisionId);
            if (existing == null) return false;
            await _locationRepository.DeleteDivisionAsync(divisionId);
            return true;
        }

        // ── Circle Methods ────────────────────────────────────────────────────

        public async Task<IEnumerable<LocationCircleDto>> GetCirclesByBlockAsync(int stateCode, int districtCode, int blockCode)
        {
            var circles = await _locationRepository.GetCirclesByBlockAsync(stateCode, districtCode, blockCode);
            return circles.Select(MapCircle);
        }

        public async Task<LocationCircleDto?> GetCircleByIdAsync(long circleId)
        {
            var c = await _locationRepository.GetCircleByIdAsync(circleId);
            return c == null ? null : MapCircle(c);
        }

        public async Task<LocationCircleDto> CreateCircleAsync(CircleUpsertRequest request)
        {
            var circle = new CircleMaster
            {
                StateCode    = request.StateCode,
                DistrictCode = request.DistrictCode,
                BlockCode    = request.BlockCode,
                CircleCode   = request.CircleCode,
                Name         = NormalizeRequired(request.Name, nameof(request.Name)),
                HindiName    = request.HindiName?.Trim(),
                IsActive     = request.IsActive
            };
            circle.Id = await _locationRepository.CreateCircleAsync(circle);
            return MapCircle(circle);
        }

        public async Task<LocationCircleDto?> UpdateCircleAsync(long circleId, CircleUpsertRequest request)
        {
            var existing = await _locationRepository.GetCircleByIdAsync(circleId);
            if (existing == null) return null;

            existing.StateCode    = request.StateCode;
            existing.DistrictCode = request.DistrictCode;
            existing.BlockCode    = request.BlockCode;
            existing.CircleCode   = request.CircleCode;
            existing.Name         = NormalizeRequired(request.Name, nameof(request.Name));
            existing.HindiName    = request.HindiName?.Trim();
            existing.IsActive     = request.IsActive;

            await _locationRepository.UpdateCircleAsync(existing);
            return MapCircle(existing);
        }

        public async Task<bool> DeleteCircleAsync(long circleId)
        {
            var existing = await _locationRepository.GetCircleByIdAsync(circleId);
            if (existing == null) return false;
            await _locationRepository.DeleteCircleAsync(circleId);
            return true;
        }

        // ── Full Hierarchy ────────────────────────────────────────────────────

        public async Task<FullLocationHierarchyDto?> GetFullHierarchyAsync(int stateCode)
        {
            var state = (await _locationRepository.GetStatesAsync())
                .FirstOrDefault(s => s.StateCode == stateCode.ToString());

            // Fetch all four levels in parallel
            var divisionsTask  = _locationRepository.GetFullHierarchyDivisionsAsync(stateCode);
            var districtsTask  = _locationRepository.GetDistrictsWithDivisionAsync(stateCode);
            var blocksTask     = _locationRepository.GetAllBlocksByStateAsync(stateCode);
            var circlesTask    = _locationRepository.GetAllCirclesByStateAsync(stateCode);

            await Task.WhenAll(divisionsTask, districtsTask, blocksTask, circlesTask);

            var divisions  = (await divisionsTask).ToList();
            var districts  = (await districtsTask).ToList();
            var blocks     = (await blocksTask).ToList();
            var circles    = (await circlesTask).ToList();

            if (!divisions.Any()) return null;

            // Build lookup dictionaries
            var divisionLookup = divisions.ToDictionary(d => d.DivisionCode);
            var districtDtoMap = new Dictionary<int, FullDistrictDto>();
            var blockDtoMap    = new Dictionary<long, FullBlockDto>();

            var result = new FullLocationHierarchyDto
            {
                StateCode   = stateCode,
                StateName   = state?.StateName ?? "Punjab",
                CountryName = DefaultCountry
            };

            foreach (var div in divisions)
            {
                result.Divisions.Add(MapDivision(div));
            }

            var divisionDtoMap = result.Divisions.ToDictionary(d => d.DivisionCode);

            foreach (var district in districts)
            {
                var distDto = MapFullDistrict(district);
                districtDtoMap[district.DistrictCode] = distDto;

                if (divisionDtoMap.TryGetValue(district.DivisionCode, out var divDto))
                {
                    divDto.Districts.Add(distDto);
                }
            }

            foreach (var block in blocks)
            {
                var blkDto = new FullBlockDto
                {
                    BlockId   = block.BlockId,
                    BlockCode = block.BlockCode,
                    BlockName = block.BlockName,
                    IsActive  = block.IsActive
                };
                blockDtoMap[block.BlockId] = blkDto;

                if (districtDtoMap.TryGetValue(block.DistrictCode, out var distDto))
                {
                    distDto.Blocks.Add(blkDto);
                }
            }

            foreach (var circle in circles)
            {
                var circDto = MapCircle(circle);
                var matchingBlock = blockDtoMap.Values
                    .FirstOrDefault(b => b.BlockCode == circle.BlockCode);
                matchingBlock?.Circles.Add(circDto);
            }

            return result;
        }

        // ── User Location Assignments (comma-separated in users table) ─────────

        public async Task<UserLocationAssignmentResponse> GetUserAssignmentsAsync(Guid userId)
        {
            var user = await _locationRepository.GetUserByIdForAssignmentAsync(userId);
            if (user == null)
                return new UserLocationAssignmentResponse { UserId = userId };

            return new UserLocationAssignmentResponse
            {
                UserId        = userId,
                StateCodes    = user.State,
                DivisionCodes = user.Division,
                DistrictCodes = user.District,
                BlockCodes    = user.Block,
                CircleCodes   = user.Circle,
            };
        }

        public async Task<UserLocationAssignmentResponse> SaveUserAssignmentsAsync(Guid userId, UserLocationAssignmentRequest request)
        {
            await _locationRepository.UpdateUserLocationsAsync(userId, request);
            return await GetUserAssignmentsAsync(userId);
        }

        // ── Private Mappers ───────────────────────────────────────────────────

        private static FullDivisionDto MapDivision(DivisionMaster d) => new()
        {
            Id           = d.Id,
            DivisionCode = d.DivisionCode,
            Name         = d.Name,
            HindiName    = d.HindiName,
            IsActive     = d.IsActive
        };

        private static FullDistrictDto MapFullDistrict(DistrictMaster d) => new()
        {
            DistrictId   = d.DistrictId,
            DistrictCode = d.DistrictCode,
            DistrictName = d.DistrictName,
            DivisionCode = d.DivisionCode,
            IsActive     = d.IsActive
        };

        private static LocationCircleDto MapCircle(CircleMaster c) => new()
        {
            Id   = c.Id,
            Name = c.Name
        };
    }
}
