using System.Security.Claims;
using api.helpdesk.Hubs;
using api.models.DTOs;
using api.models.Entities;
using api.models.Responses;
using api.services.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace api.helpdesk.Controllers.v1;

// CRUD endpoints for tickets. All endpoints require a valid JWT.
// Access is scoped by role ("admin") and granular permissions (e.g. READ_TICKET, CREATE_TICKET).
[ApiController]
[Route("api/v1/[controller]")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class TicketController : ControllerBase
{
    private readonly ITicketRepository _ticketRepo;
    private readonly ITicketMessageRepository _msgRepo;
    private readonly IWebHostEnvironment _env;
    private readonly IHubContext<ChatHub> _hubContext;

    public TicketController(ITicketRepository ticketRepo, ITicketMessageRepository msgRepo, IWebHostEnvironment env, IHubContext<ChatHub> hubContext)
    {
        _ticketRepo = ticketRepo;
        _msgRepo = msgRepo;
        _env = env;
        _hubContext = hubContext;
    }

    // Reads the Role claim from the JWT. Defaults to "viewer" if no role claim is present.
    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? "viewer";

    // Attempts to extract the user's integer ID from multiple JWT claim types
    // (NameIdentifier, nameid, sub). Returns true if a valid ID is found.
    private bool TryGetCurrentUserId(out int currentUserId)
    {
        currentUserId = 0;

        var claimValues = User.FindAll(ClaimTypes.NameIdentifier)
            .Select(c => c.Value)
            .Concat(User.FindAll("nameid").Select(c => c.Value))
            .Concat(User.FindAll("sub").Select(c => c.Value));

        foreach (var value in claimValues)
        {
            if (int.TryParse(value, out currentUserId))
                return true;
        }

        return false;
    }

    // GET /api/v1/ticket — Returns all accessible tickets (list view, no user details).
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Ticket>>> GetAll()
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var tickets = await _ticketRepo.GetAll(currentUserId, CurrentRole);
        return Ok(tickets);
    }

    // GET /api/v1/ticket/inbox — Returns tickets in the user's inbox, with user names.
    [HttpGet("inbox")]
    public async Task<ActionResult<IEnumerable<TicketInboxResponse>>> GetInbox()
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var tickets = await _ticketRepo.GetInbox(currentUserId, CurrentRole);
        return Ok(tickets);
    }

    // GET /api/v1/ticket/{id} — Returns a single ticket by ID (no user details).
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Ticket>> GetById(int id)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var ticket = await _ticketRepo.GetById(id, currentUserId, CurrentRole);
        if (ticket == null) return Forbid();
        return Ok(ticket);
    }

    // GET /api/v1/ticket/{id}/detail — Returns a single ticket with full user/contact info.
    [HttpGet("{id:int}/detail")]
    public async Task<ActionResult<TicketDetailResponse>> GetDetail(int id)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var ticket = await _ticketRepo.GetDetail(id, currentUserId, CurrentRole);
        if (ticket == null) return Forbid();
        return Ok(ticket);
    }

    // POST /api/v1/ticket — Creates a new ticket for the authenticated user.
    [HttpPost]
    public async Task<ActionResult<TicketCreateResponse>> Create([FromBody] TicketCreateDTO? dto)
    {
        if (dto == null)
            return BadRequest(new TicketCreateResponse { Estado = false, Codigo = 400, Mensaje = "Request body is required" });

        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var result = await _ticketRepo.Create(dto, currentUserId);
        return result.Estado
            ? CreatedAtAction(nameof(GetById), new { id = result.TicketId }, result)
            : result.Codigo == 403 ? Forbid() : BadRequest(result);
    }

    // PUT /api/v1/ticket/{id} — Updates an existing ticket (partial update).
    [HttpPut("{id:int}")]
    public async Task<ActionResult<GeneralResponse>> Update(int id, [FromBody] TicketUpdateDTO? dto)
    {
        if (dto == null)
            return BadRequest(new GeneralResponse { Estado = false, Codigo = 400, Mensaje = "Request body is required" });

        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var result = await _ticketRepo.Update(id, dto, currentUserId, CurrentRole);
        if (result.Codigo == 403) return Forbid();
        if (result.Codigo == 404) return NotFound(result);
        return Ok(result);
    }

    // DELETE /api/v1/ticket/{id} — Soft-deletes a ticket (sets IsDeleted = 1).
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<GeneralResponse>> SoftDelete(int id)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var result = await _ticketRepo.SoftDelete(id, currentUserId, CurrentRole);
        if (result.Codigo == 403) return Forbid();
        if (result.Codigo == 404) return NotFound(result);
        return Ok(result);
    }

    // DELETE /api/v1/ticket/{id}/hard — Permanently removes a ticket. Admin-only via [Authorize(Roles = "admin")].
    [HttpDelete("{id:int}/hard")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "admin")]
    public async Task<ActionResult<GeneralResponse>> HardDelete(int id)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var result = await _ticketRepo.HardDelete(id, currentUserId, CurrentRole);
        if (result.Codigo == 403) return Forbid();
        if (result.Codigo == 404) return NotFound(result);
        return Ok(result);
    }

    // GET /api/v1/ticket/{ticketId}/messages — Returns all messages for a ticket.
    // Accessible to admins, users with READ_TICKET, the creator, or the assigned user.
    [HttpGet("{ticketId:int}/messages")]
    public async Task<ActionResult<List<TicketMessageResponse>>> GetMessages(int ticketId)
    {
        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var messages = await _msgRepo.GetMessages(ticketId, currentUserId, CurrentRole);
        return Ok(messages);
    }

    // POST /api/v1/ticket/{ticketId}/messages — Sends a text message in a ticket.
    // Body: { "content": "..." }
    [HttpPost("{ticketId:int}/messages")]
    public async Task<ActionResult<GeneralResponse>> SendMessage(int ticketId, [FromBody] SendMessageDTO? dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Content))
            return BadRequest(new GeneralResponse { Estado = false, Codigo = 400, Mensaje = "Content is required" });

        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var result = await _msgRepo.SendMessage(ticketId, currentUserId, dto.Content);
        if (result.Codigo == 404) return NotFound(result);
        if (!result.Estado) return BadRequest(result);

        // Broadcast the new message to all connected clients in this ticket group
        var messages = await _msgRepo.GetMessages(ticketId, currentUserId, CurrentRole);
        var newMsg = messages.LastOrDefault();
        if (newMsg != null)
        {
            await _hubContext.Clients.Group($"ticket-{ticketId}").SendAsync("ReceiveMessage", newMsg);
        }

        return Ok(result);
    }

    // POST /api/v1/ticket/{ticketId}/images — Uploads an image and returns the URL.
    // The image is then typically sent as a message via the /messages endpoint.
    [HttpPost("{ticketId:int}/images")]
    [RequestSizeLimit(11_000_000)] // ~10 MB + overhead
    public async Task<ActionResult> UploadImage(int ticketId, IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { estado = false, mensaje = "No file uploaded" });

        if (!file.ContentType.StartsWith("image/"))
            return BadRequest(new { estado = false, mensaje = "Only image files are allowed" });

        if (file.Length > 10 * 1024 * 1024)
            return BadRequest(new { estado = false, mensaje = "File exceeds 10 MB limit" });

        if (!TryGetCurrentUserId(out int currentUserId))
            return Unauthorized();

        var uploadDir = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads");
        await using var fileStream = file.OpenReadStream();
        var imageUrl = await _msgRepo.UploadImage(ticketId, currentUserId, fileStream, file.FileName, uploadDir);
        if (imageUrl == null)
            return NotFound(new { estado = false, mensaje = "Ticket not found" });

        return Ok(new { estado = true, imageUrl });
    }
}
