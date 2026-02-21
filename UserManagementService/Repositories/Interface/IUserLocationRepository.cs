using System.Collections.Generic;
using System.Threading.Tasks;
using UserManagementService.Entities;

namespace UserManagementService.Repositories.Interface
{
    public interface IUserLocationRepository
    {
        /// <summary>Returns all location assignments for a user.</summary>
        Task<IEnumerable<UserLocationAssignment>> GetByUserIdAsync(Guid userId);

        /// <summary>
        /// Replaces all assignments for a user atomically (delete-then-insert).
        /// Pass an empty list to clear all assignments.
        /// </summary>
        Task ReplaceAssignmentsAsync(Guid userId, IEnumerable<UserLocationAssignment> assignments);

        /// <summary>Deletes all assignments for a user.</summary>
        Task DeleteByUserIdAsync(Guid userId);
    }
}
