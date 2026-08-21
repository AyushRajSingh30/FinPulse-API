using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace taskmanager.Application.DTOs.RequestDto
{
    public class UpdateRolePermissionDto
    {
        [Required]
        public string UserId { get; set; }

        [Required]
        public List<string> Permissions { get; set; }
    }
}
