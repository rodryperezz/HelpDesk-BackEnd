using api.models.Entities;
using api.services.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace api.helpdesk.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class AreaController : ControllerBase
{
    private readonly AppDbContext _db;

    public AreaController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult> GetAll()
    {
        var areas = await _db.Areas.AsNoTracking().ToListAsync();
        return Ok(areas);
    }
}