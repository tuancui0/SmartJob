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
            if (query.Page < 1) query.Page = 1;
            if (query.PageSize < 1) query.PageSize = 10;
            if (query.PageSize > 100) query.PageSize = 100;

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
        public async Task<ApiResponse<object>> DeleteJobAsync(int jobId)
        {
            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null)
                return new ApiResponse<object> { StatusCode = 404, Success = false, Message = "Không tìm thấy tin tuyển dụng" };

            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Đã xóa tin tuyển dụng"
            };
        }

        public async Task<ApiResponse<PagedResult<JobReportDto>>> GetJobReportsAsync(int jobId, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var reportsQuery = _context.JobReports
                .Include(r => r.User)
                .Include(r => r.Job)
                .Where(r => r.JobId == jobId)
                .AsQueryable();

            var totalCount = await reportsQuery.CountAsync();
            var reports = await reportsQuery
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = reports.Select(r => new JobReportDto
            {
                Id = r.Id,
                UserId = r.UserId,
                UserName = r.User?.FullName ?? r.User?.UserName ?? "Unknown",
                UserEmail = r.User?.Email ?? "N/A",
                JobId = r.JobId,
                JobTitle = r.Job?.Title ?? "N/A",
                Reason = r.Reason,
                Description = r.Description,
                CreatedAt = r.CreatedAt,
                IsResolved = r.IsResolved
            }).ToList();

            var paged = new PagedResult<JobReportDto>(dtos, totalCount, page, pageSize);

            return new ApiResponse<PagedResult<JobReportDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách báo cáo thành công",
                Data = paged
            };
        }

        public async Task<ApiResponse<object>> ResolveReportAsync(int reportId, bool resolved)
        {
            var report = await _context.JobReports.FindAsync(reportId);
            if (report == null)
                return new ApiResponse<object> { StatusCode = 404, Success = false, Message = "Không tìm thấy báo cáo" };

            report.IsResolved = resolved;
            await _context.SaveChangesAsync();

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = resolved ? "Đã đánh dấu báo cáo đã xử lý" : "Đã bỏ đánh dấu xử lý"
            };
        }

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
                Message = "Lấy thống kê thành công",
                Data = dto
            };
        }
        #endregion
        public async Task<ApiResponse<PagedResult<AdminJobDto>>> GetAllJobsAsync(AdminJobQueryParams query)
        {
            if (query.Page < 1) query.Page = 1;
            if (query.PageSize < 1) query.PageSize = 10;
            if (query.PageSize > 100) query.PageSize = 100;

            var jobsQuery = _context.Jobs
                .Include(j => j.Employer)
                .Include(j => j.JobReports)
                .AsQueryable();

            // Filter by search
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.ToLower().Trim();
                jobsQuery = jobsQuery.Where(j =>
                    j.Title.ToLower().Contains(search) ||
                    (j.Employer.CompanyName != null && j.Employer.CompanyName.ToLower().Contains(search)));
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                jobsQuery = jobsQuery.Where(j => j.Status == query.Status);
            }

            // Sorting
            jobsQuery = query.SortBy?.ToLower() switch
            {
                "createdat" => jobsQuery.OrderBy(j => j.CreatedAt),
                "title" => jobsQuery.OrderBy(j => j.Title),
                _ => jobsQuery.OrderByDescending(j => j.CreatedAt)
            };

            var totalCount = await jobsQuery.CountAsync();
            var jobs = await jobsQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var dtos = jobs.Select(j => new AdminJobDto
            {
                Id = j.Id,
                Title = j.Title,
                CompanyName = j.Employer?.CompanyName ?? "N/A",
                EmployerId = j.Employer?.Id.ToString() ?? string.Empty,
                JobType = j.JobType ?? string.Empty,
                Status = j.Status ?? "Pending",
                IsActive = j.IsActive,
                CreatedAt = j.CreatedAt,
                ApprovedAt = j.ApprovedAt,
                RejectedReason = j.RejectedReason,
                ApplicationCount = j.JobApplications?.Count ?? 0,
                ReportCount = j.JobReports?.Count ?? 0
            }).ToList();

            var paged = new PagedResult<AdminJobDto>(dtos, totalCount, query.Page, query.PageSize);

            return new ApiResponse<PagedResult<AdminJobDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách việc làm thành công",
                Data = paged
            };
        }

        public async Task<ApiResponse<object>> ApproveJobAsync(int jobId)
        {
            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null)
                return new ApiResponse<object>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy việc làm"
                };

            job.Status = "Approved";
            job.ApprovedAt = DateTime.UtcNow;
            job.RejectedReason = null;
            job.IsActive = true;
            job.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Phê duyệt việc làm thành công"
            };
        }

        public async Task<ApiResponse<object>> RejectJobAsync(int jobId, string reason)
        {
            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null)
                return new ApiResponse<object>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy việc làm"
                };

            if (string.IsNullOrWhiteSpace(reason))
                return new ApiResponse<object>
                {
                    StatusCode = 400,
                    Success = false,
                    Message = "Vui lòng cung cấp lý do từ chối"
                };

            job.Status = "Rejected";
            job.RejectedReason = reason;
            job.ApprovedAt = null;
            job.IsActive = false;
            job.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Từ chối việc làm thành công"
            };
        }

        public async Task<ApiResponse<PagedResult<AdminEmployerDto>>> GetAllEmployersAsync(AdminEmployerQueryParams query)
        {
            if (query.Page < 1) query.Page = 1;
            if (query.PageSize < 1) query.PageSize = 10;
            if (query.PageSize > 100) query.PageSize = 100;

            var employersQuery = _context.Employers
                .Include(e => e.User)
                .AsQueryable();

            // Filter by search
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.ToLower().Trim();
                employersQuery = employersQuery.Where(e =>
                    e.CompanyName.ToLower().Contains(search) ||
                    (e.User.Email != null && e.User.Email.ToLower().Contains(search)));
            }

            // Sorting
            employersQuery = query.SortBy?.ToLower() switch
            {
                "companyname" => employersQuery.OrderBy(e => e.CompanyName),
                "createdat" => employersQuery.OrderBy(e => e.CreatedAt),
                _ => employersQuery.OrderByDescending(e => e.CreatedAt)
            };

            var totalCount = await employersQuery.CountAsync();
            var employers = await employersQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var dtos = employers.Select(e => new AdminEmployerDto
            {
                Id = e.Id,
                CompanyName = e.CompanyName,
                Email = e.User?.Email ?? string.Empty,
                Phone = e.User?.PhoneNumber ?? string.Empty,
                Address = e.CompanyAddress ?? string.Empty,
                ActiveJobCount = _context.Jobs.Count(j => j.EmployerId == e.Id && j.Status == "Approved"),
                TotalJobPosted = _context.Jobs.Count(j => j.EmployerId == e.Id),
                CreatedAt = e.CreatedAt
            }).ToList();

            var paged = new PagedResult<AdminEmployerDto>(dtos, totalCount, query.Page, query.PageSize);

            return new ApiResponse<PagedResult<AdminEmployerDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách nhà tuyển dụng thành công",
                Data = paged
            };
        }

        public async Task<ApiResponse<PagedResult<AdminCandidateDto>>> GetAllCandidatesAsync(AdminCandidateQueryParams query)
        {
            if (query.Page < 1) query.Page = 1;
            if (query.PageSize < 1) query.PageSize = 10;
            if (query.PageSize > 100) query.PageSize = 100;

            var candidatesQuery = _context.CandidateProfiles
                .Include(c => c.User)
                .AsQueryable();

            // Filter by search
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.ToLower().Trim();
                candidatesQuery = candidatesQuery.Where(c =>
                    (c.User.FullName != null && c.User.FullName.ToLower().Contains(search)) ||
                    (c.User.Email != null && c.User.Email.ToLower().Contains(search)));
            }

            // Sorting
            candidatesQuery = query.SortBy?.ToLower() switch
            {
                "fullname" => candidatesQuery.OrderBy(c => c.User.FullName),
                "createdat" => candidatesQuery.OrderBy(c => c.CreatedAt),
                _ => candidatesQuery.OrderByDescending(c => c.CreatedAt)
            };

            var totalCount = await candidatesQuery.CountAsync();
            var candidates = await candidatesQuery
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            var dtos = candidates.Select(c => new AdminCandidateDto
            {
                Id = c.User.Id,
                FullName = c.User.FullName ?? string.Empty,
                Email = c.User.Email ?? string.Empty,
                Phone = c.User.PhoneNumber ?? string.Empty,
                Location = c.PreferredLocation ?? string.Empty,
                AppliedJobCount = _context.JobApplications.Count(a => a.CandidateProfileId == c.Id),
                SavedJobCount = _context.SavedJobs.Count(s => s.CandidateProfileId == c.Id),
                CreatedAt = c.CreatedAt
            }).ToList();

            var paged = new PagedResult<AdminCandidateDto>(dtos, totalCount, query.Page, query.PageSize);

            return new ApiResponse<PagedResult<AdminCandidateDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách ứng viên thành công",
                Data = paged
            };
        }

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
