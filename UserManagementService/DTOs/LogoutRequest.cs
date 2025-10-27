using System.ComponentModel.DataAnnotations;

namespace UserManagementService.DTOs
{
    public class LogoutRequest
    {
        [Required]
        public Guid UserId { get; set; }
    }
}
