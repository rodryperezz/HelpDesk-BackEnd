using System.ComponentModel.DataAnnotations;

namespace api.models.DTOs;

public class UpdateUserRoleDTO
{
    [Required]
    public string Role { get; set; } = string.Empty;
}