using api.models.DTOs;
using api.models.Responses;
using api.services.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace api.helpdesk.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserRepository _userRepo;

    public UserController(IUserRepository userRepo)
    {
        _userRepo = userRepo;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserListResponse>>> GetAll()
    {
        var users = await _userRepo.GetAllUsers();
        return Ok(users);
    }

    [HttpPut("{id}/area")]
    public async Task<ActionResult<GeneralResponse>> UpdateArea(int id, [FromBody] UpdateUserAreaDTO dto)
    {
        if (dto == null)
            return BadRequest(new GeneralResponse { Estado = false, Codigo = 400, Mensaje = "Request body is required" });

        var result = await _userRepo.UpdateUserArea(id, dto);
        if (!result.Estado)
            return BadRequest(result);

        return Ok(result);
    }

    [HttpPut("{id}/role")]
    public async Task<ActionResult<GeneralResponse>> UpdateRole(int id, [FromBody] UpdateUserRoleDTO dto)
    {
        if (dto == null)
            return BadRequest(new GeneralResponse { Estado = false, Codigo = 400, Mensaje = "Request body is required" });

        var result = await _userRepo.UpdateUserRole(id, dto);
        if (!result.Estado)
            return BadRequest(result);

        return Ok(result);
    }
}