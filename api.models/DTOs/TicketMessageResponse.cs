namespace api.models.DTOs;

public class TicketMessageResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserFullname { get; set; } = string.Empty;
    public string UserUsername { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
