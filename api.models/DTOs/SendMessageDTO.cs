using System.ComponentModel.DataAnnotations;

namespace api.models.DTOs;

public class SendMessageDTO
{
    [Required]
    public string Content { get; set; } = string.Empty;
}
