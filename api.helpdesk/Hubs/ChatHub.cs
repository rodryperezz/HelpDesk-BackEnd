using System.Security.Claims;
using api.models.DTOs;
using api.services.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace api.helpdesk.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ITicketMessageRepository _msgRepo;

    public ChatHub(ITicketMessageRepository msgRepo)
    {
        _msgRepo = msgRepo;
    }

    private int CurrentUserId
    {
        get
        {
            var claim = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? Context.User?.FindFirst("nameid")?.Value
                ?? Context.User?.FindFirst("sub")?.Value;
            int.TryParse(claim, out var id);
            return id;
        }
    }

    private string CurrentUsername => Context.User?.FindFirst("username")?.Value
        ?? Context.User?.FindFirst(ClaimTypes.Name)?.Value
        ?? $"Usuario#{CurrentUserId}";

    public async Task JoinTicketGroup(int ticketId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"ticket-{ticketId}");
    }

    public async Task LeaveTicketGroup(int ticketId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ticket-{ticketId}");
    }

    public async Task NotifyTyping(int ticketId)
    {
        await Clients.OthersInGroup($"ticket-{ticketId}").SendAsync("UserTyping", new
        {
            userId = CurrentUserId,
            username = CurrentUsername,
            ticketId
        });
    }
}
