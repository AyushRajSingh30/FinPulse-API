using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace leadtracker.Application.DTOs.RequestDto
{
    public class UpdateRolePermissionDto
    {
        [Required]
        public string UserId { get; set; }

        [Required]
        public List<string> Permissions { get; set; }
    }
}
