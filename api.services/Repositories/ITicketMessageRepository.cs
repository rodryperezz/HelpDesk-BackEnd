using api.models.DTOs;
using api.models.Responses;

namespace api.services.Repositories;

public interface ITicketMessageRepository
{
    Task<List<TicketMessageResponse>> GetMessages(int ticketId, int currentUserId, string role);
    Task<GeneralResponse> SendMessage(int ticketId, int userId, string content);
    Task<string?> UploadImage(int ticketId, int userId, Stream fileStream, string fileName, string uploadDir);
}
