using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace UserManagementService.DTOs
{
    public class RolePermissionBulkRemoveDto
    {
        [Required]
        public int RoleId { get; set; }

        [Required]
        public IEnumerable<Guid> PermissionIds { get; set; } = Enumerable.Empty<Guid>();
    }
}

