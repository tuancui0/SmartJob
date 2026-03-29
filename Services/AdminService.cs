// Services/AdminService.cs
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using api.Data;
using api.DTOs.Admin;
using api.Helpers;
using api.Interfaces;
using api.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.DTOs.Paging;

namespace api.Services
{
    public class AdminService : IAdminService
    {
        private readonly ApplicationDBContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IMapper _mapper;

        public AdminService(ApplicationDBContext context, UserManager<User> userManager, IMapper mapper)
        {
            _context = context;
            _userManager = userManager;
            _mapper = mapper;
        }

        #region User Management
        public async Task<ApiResponse<PagedResult<AdminUserDto>>> GetAllUsersAsync(AdminUserQueryParams query)
        {
            var usersQuery = _context.Users
                .Include(u => u.CandidateProfile)
                .Include(u => u.Employer)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.ToLower().Trim();
                usersQuery = usersQuery.Where(u =>
                    (u.Email != null && u.Email.ToLower().Contains(search)) ||
                    (u.FullName != null && u.FullName.ToLower().Contains(search)) ||
                    (u.UserName != null && u.UserName.ToLower().Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(query.Role))
            {
                usersQuery = usersQuery.Where(u => _context.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .Any(name => name == query.Role));
            }

            if (query.EmailConfirmed.HasValue)
            {
                usersQuery = usersQuery.Where(u => u.EmailConfirmed == query.EmailConfirmed.Value);
            }

            usersQuery = query.SortBy?.ToLower() switch
            {
                "createdat" => usersQuery.OrderBy(u => u.CreatedAt),
                "fullname" => usersQuery.OrderBy(u => u.FullName),
                _ => usersQuery.OrderByDescending(u => u.CreatedAt)
            };

            var totalCount = await usersQuery.CountAsync();
            var users = await usersQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var dtos = _mapper.Map<List<AdminUserDto>>(users);

            foreach (var dto in dtos)
            {
                var user = users.FirstOrDefault(u => u.Id == dto.Id);
                if (user != null)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    dto.Roles = roles.ToList();
                    dto.PrimaryRole = DeterminePrimaryRole(roles);
                }
            }

            var paged = new PagedResult<AdminUserDto>(dtos, totalCount, query.Page, query.PageSize);

            return new ApiResponse<PagedResult<AdminUserDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách người dùng thành công",
                Data = paged
            };
        }

        public async Task<ApiResponse<AdminUserDetailDto>> GetUserDetailAsync(string userId)
        {
            var user = await _context.Users
                .Include(u => u.CandidateProfile)
                .Include(u => u.Employer)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return new ApiResponse<AdminUserDetailDto> 
                { 
                    StatusCode = 404, 
                    Success = false, 
                    Message = "Không tìm thấy người dùng" 
                };

            var dto = _mapper.Map<AdminUserDetailDto>(user);
            var roles = await _userManager.GetRolesAsync(user);
            dto.Roles = roles.ToList();
            dto.PrimaryRole = DeterminePrimaryRole(roles);

            return new ApiResponse<AdminUserDetailDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy thông tin chi tiết thành công",
                Data = dto
            };
        }

        public async Task<ApiResponse<object>> UpdateUserRoleAsync(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new ApiResponse<object> { StatusCode = 404, Success = false, Message = "Không tìm thấy người dùng" };

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Any()) 
                await _userManager.RemoveFromRolesAsync(user, currentRoles);

            var result = await _userManager.AddToRoleAsync(user, newRole);

            return result.Succeeded
                ? new ApiResponse<object> { StatusCode = 200, Success = true, Message = "Cập nhật vai trò thành công" }
                : new ApiResponse<object> { StatusCode = 400, Success = false, Message = "Không thể cập nhật vai trò" };
        }

        public async Task<ApiResponse<object>> LockoutUserAsync(string userId, bool lockout)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new ApiResponse<object> { StatusCode = 404, Success = false, Message = "Không tìm thấy người dùng" };

            await _userManager.SetLockoutEndDateAsync(user, lockout ? DateTimeOffset.MaxValue : null);

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = lockout ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản"
            };
        }

        public async Task<ApiResponse<object>> DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return new ApiResponse<object> { StatusCode = 404, Success = false, Message = "Không tìm thấy người dùng" };

            // Nếu model User không có IsDeleted, dùng cách này thay thế
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<object> 
            { 
                StatusCode = 200, 
                Success = true, 
                Message = "Đã khóa và đánh dấu xóa người dùng" 
            };
        }
        #endregion

        #region Dashboard
        public async Task<ApiResponse<AdminDashboardDto>> GetDashboardStatsAsync()
        {
            var totalUsers = await _context.Users.CountAsync();
            var totalCandidates = await _context.CandidateProfiles.CountAsync();
            var totalEmployers = await _context.Employers.CountAsync();
            var totalJobs = await _context.Jobs.CountAsync();
            var activeJobs = await _context.Jobs.CountAsync(j => j.IsActive);
            var totalApplications = await _context.JobApplications.CountAsync();
            var pendingApplications = await _context.JobApplications.CountAsync(a => a.Status == "Pending");

            var dto = new AdminDashboardDto
            {
                TotalUsers = totalUsers,
                TotalCandidates = totalCandidates,
                TotalEmployers = totalEmployers,
                TotalJobs = totalJobs,
                ActiveJobs = activeJobs,
                TotalApplications = totalApplications,
                PendingApplications = totalApplications > 0 
                    ? (decimal)Math.Round((pendingApplications * 100.0) / totalApplications, 1) 
                    : 0
            };

            return new ApiResponse<AdminDashboardDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy thống kê dashboard thành công",
                Data = dto
            };
        }
        #endregion

        #region Các method chưa implement
        public Task<ApiResponse<PagedResult<AdminJobDto>>> GetAllJobsAsync(AdminJobQueryParams query)
            => Task.FromResult(new ApiResponse<PagedResult<AdminJobDto>>
            {
                StatusCode = 501,
                Success = false,
                Message = "Chức năng đang được phát triển"
            });

        public Task<ApiResponse<object>> ApproveJobAsync(int jobId)
            => Task.FromResult(new ApiResponse<object>
            {
                StatusCode = 501,
                Success = false,
                Message = "Chức năng đang được phát triển"
            });

        public Task<ApiResponse<object>> RejectJobAsync(int jobId, string reason)
            => Task.FromResult(new ApiResponse<object>
            {
                StatusCode = 501,
                Success = false,
                Message = "Chức năng đang được phát triển"
            });

        public Task<ApiResponse<PagedResult<AdminEmployerDto>>> GetAllEmployersAsync(AdminEmployerQueryParams query)
            => Task.FromResult(new ApiResponse<PagedResult<AdminEmployerDto>>
            {
                StatusCode = 501,
                Success = false,
                Message = "Chức năng đang được phát triển"
            });

        public Task<ApiResponse<PagedResult<AdminCandidateDto>>> GetAllCandidatesAsync(AdminCandidateQueryParams query)
            => Task.FromResult(new ApiResponse<PagedResult<AdminCandidateDto>>
            {
                StatusCode = 501,
                Success = false,
                Message = "Chức năng đang được phát triển"
            });

#endregion

        private static string DeterminePrimaryRole(IList<string> roles)
        {
            if (roles.Contains("Admin")) return "Admin";
            if (roles.Contains("Employer")) return "Employer";
            if (roles.Contains("Candidate")) return "Candidate";
            return "User";
        }
    }
}