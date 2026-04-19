// Services/Interfaces/IEmployerService.cs
using api.DTOs.Employer;
using api.DTOs.Paging;
using api.Helpers;

namespace api.Interfaces
{
    public interface IEmployerService
    {
        Task<ApiResponse<EmployerDto>> GetByIdAsync(int id);
        Task<ApiResponse<EmployerDto>> GetByUserIdAsync(string userId);
        Task<ApiResponse<PagedResult<EmployerDto>>> GetAllAsync(string? search = null, int page = 1, int pageSize = 12);
        Task<ApiResponse<EmployerDto>> CreateAsync(CreateEmployerDto dto);
        Task<ApiResponse<EmployerDto>> UpdateAsync(int id, UpdateEmployerDto dto);
        Task<ApiResponse<object>> DeleteAsync(int id);
        Task<List<EmployerDto>> GetTopEmployersAsync(int count);
    }
}
