// Interfaces/IAdminService.cs
using api.DTOs.Admin;
using api.DTOs.Paging;
using api.Helpers;

namespace api.Interfaces
{
    public interface IAdminService
    {
        // User Management
        Task<ApiResponse<PagedResult<AdminUserDto>>> GetAllUsersAsync(AdminUserQueryParams query);
        Task<ApiResponse<AdminUserDetailDto>> GetUserDetailAsync(string userId);
        Task<ApiResponse<object>> UpdateUserRoleAsync(string userId, string newRole);
        Task<ApiResponse<object>> LockoutUserAsync(string userId, bool lockout);
        Task<ApiResponse<object>> DeleteUserAsync(string userId);

        // Dashboard
        Task<ApiResponse<AdminDashboardDto>> GetDashboardStatsAsync();

        // Job Management (bạn có thể implement sau)
        Task<ApiResponse<PagedResult<AdminJobDto>>> GetAllJobsAsync(AdminJobQueryParams query);
        Task<ApiResponse<object>> ApproveJobAsync(int jobId);
        Task<ApiResponse<object>> RejectJobAsync(int jobId, string reason);
        Task<ApiResponse<object>> DeleteJobAsync(int jobId);
        Task<ApiResponse<PagedResult<JobReportDto>>> GetJobReportsAsync(int jobId, int page = 1, int pageSize = 10);
        Task<ApiResponse<object>> ResolveReportAsync(int reportId, bool resolved);

        // Employer & Candidate Overview
        Task<ApiResponse<PagedResult<AdminEmployerDto>>> GetAllEmployersAsync(AdminEmployerQueryParams query);
        Task<ApiResponse<PagedResult<AdminCandidateDto>>> GetAllCandidatesAsync(AdminCandidateQueryParams query);

    }
}