using api.models.DTOs;
using api.models.Responses;

namespace api.services.Repositories;

public interface IUserRepository
{
    Task<IEnumerable<UserListResponse>> GetAllUsers();
    Task<GeneralResponse> UpdateUserRole(int userId, UpdateUserRoleDTO dto);
    Task<GeneralResponse> UpdateUserArea(int id, UpdateUserAreaDTO dto);

}