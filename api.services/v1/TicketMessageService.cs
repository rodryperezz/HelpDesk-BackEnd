using api.models.DTOs;
using api.models.Entities;
using api.models.Responses;
using api.services.Data;
using api.services.Repositories;
using Microsoft.EntityFrameworkCore;

namespace api.services.v1;

public class TicketMessageService : ITicketMessageRepository
{
    private readonly AppDbContext _db;

    public TicketMessageService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<TicketMessageResponse>> GetMessages(int ticketId, int currentUserId, string role)
    {
        var canReadAll = await HasFunction(currentUserId, "READ_TICKET");

        var ticket = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId && t.IsDeleted == 0);
        if (ticket == null) return new List<TicketMessageResponse>();

        var canView = canReadAll
            || string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase)
            || ticket.CreatedById == currentUserId
            || ticket.AssignedToId == currentUserId;

        if (!canView) return new List<TicketMessageResponse>();

        return await (
            from m in _db.TicketMessages.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.TicketId == ticketId
            orderby m.CreatedAt ascending
            select new TicketMessageResponse
            {
                Id = m.Id,
                UserId = m.UserId,
                UserFullname = u.Fullname ?? string.Empty,
                UserUsername = u.Username ?? string.Empty,
                Content = m.Content,
                CreatedAt = m.CreatedAt
            }).ToListAsync();
    }

    public async Task<GeneralResponse> SendMessage(int ticketId, int userId, string content)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId && t.IsDeleted == 0);
        if (ticket == null)
            return new GeneralResponse { Estado = false, Codigo = 404, Mensaje = "Ticket not found" };

        if (string.Equals(ticket.Status, "closed", StringComparison.OrdinalIgnoreCase))
            return new GeneralResponse { Estado = false, Codigo = 400, Mensaje = "Ticket is closed" };

        var message = new TicketMessage
        {
            TicketId = ticketId,
            UserId = userId,
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.TicketMessages.Add(message);

        try
        {
            await _db.SaveChangesAsync();
            return new GeneralResponse { Estado = true, Codigo = 1, Mensaje = "Message sent" };
        }
        catch (DbUpdateException ex)
        {
            return new GeneralResponse
            {
                Estado = false,
                Codigo = 500,
                Mensaje = $"Database error: {ex.InnerException?.Message ?? ex.Message}"
            };
        }
    }

    public async Task<string?> UploadImage(int ticketId, int userId, Stream fileStream, string fileName, string uploadDir)
    {
        var ticket = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId && t.IsDeleted == 0);
        if (ticket == null) return null;

        var dir = Path.Combine(uploadDir, $"ticket-{ticketId}");
        Directory.CreateDirectory(dir);

        var ext = Path.GetExtension(fileName);
        var savedName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(dir, savedName);

        await using var fs = new FileStream(filePath, FileMode.Create);
        await fileStream.CopyToAsync(fs);

        return $"/uploads/ticket-{ticketId}/{savedName}";
    }

    private async Task<bool> HasFunction(int userId, string functionName)
    {
        return await (
            from ur in _db.UserRoles
            join a in _db.AccessToFuncPerRoles on ur.Id_Roles equals a.Id_Role
            join f in _db.TicketFunctions on a.Id_Function equals f.Id
            where ur.Id_User == userId && f.Function == functionName
            select 1
        ).AnyAsync();
    }
}
