using api.models.DTOs;
using api.models.Entities;
using api.models.Responses;
using api.services.Data;
using api.services.Repositories;
using Microsoft.EntityFrameworkCore;

namespace api.services.v1;

public class UserService : IUserRepository
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<UserListResponse>> GetAllUsers()
    {
        return await (
            from u in _db.Users.AsNoTracking()
            join ur in _db.UserRoles.AsNoTracking() on u.Id equals ur.Id_User into userRoles
            from ur in userRoles.DefaultIfEmpty()
            join r in _db.Roles.AsNoTracking() on ur.Id_Roles equals r.Id into roles
            from r in roles.DefaultIfEmpty()
            select new UserListResponse
            {
                UserId = u.Id,
                Username = u.Username ?? "",
                Fullname = u.Fullname ?? "",
                Email = u.Email ?? "",
                Role = r.Role_Name ?? "viewer",
                Active = u.Active
            }
        ).ToListAsync();
    }

    public async Task<GeneralResponse> UpdateUserArea(int id, UpdateUserAreaDTO dto)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null)
            return new GeneralResponse { Estado = false, Codigo = 404, Mensaje = "Usuario no encontrado" };

        user.Area = dto.AreaId;
        await _db.SaveChangesAsync();

        return new GeneralResponse { Estado = true, Codigo = 1, Mensaje = "Área actualizada correctamente" };
    }

    public async Task<GeneralResponse> UpdateUserRole(int userId, UpdateUserRoleDTO dto)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return new GeneralResponse { Estado = false, Codigo = 404, Mensaje = "Usuario no encontrado" };

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Role_Name == dto.Role);
        if (role == null)
            return new GeneralResponse { Estado = false, Codigo = 400, Mensaje = "Rol inválido" };

        user.Role = role.Id;

        _db.UserRoles.RemoveRange(user.UserRoles);
        user.UserRoles.Add(new UserRole { Id_User = user.Id, Id_Roles = role.Id });

        await _db.SaveChangesAsync();

        return new GeneralResponse { Estado = true, Codigo = 1, Mensaje = "Rol actualizado correctamente" };
    }
}