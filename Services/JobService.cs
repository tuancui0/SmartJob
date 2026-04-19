using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.Data;
using api.DTOs.Paging;
using api.Helpers;
using api.Models;
using api.Interfaces;
using api.DTOs.Job;
using api.DTOs.Job;

namespace api.Services
{
    public class JobService : IJobService
    {
        private readonly ApplicationDBContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<JobService> _logger;
        private readonly NotificationService _notificationService;

        public JobService(
            ApplicationDBContext context,
            IHttpContextAccessor httpContextAccessor,
            ILogger<JobService> logger,
            NotificationService notificationService)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
            _notificationService = notificationService;
        }

        // ──────────────────── PUBLIC APIs ────────────────────

        public async Task<ApiResponse<PagedResult<JobListDto>>> GetPublicJobsAsync(
            string? keyword = null,
            string? location = null,
            decimal? salaryMin = null,
            decimal? salaryMax = null,
            string? jobType = null,
            string? experienceLevel = null,
            string? sort = "latest",
            int page = 1,
            int pageSize = 20,
            int? employerId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Jobs
                .AsNoTracking()
                .Where(j => j.Status == "Approved" && j.IsActive && j.Deadline >= DateTime.UtcNow.Date);

            query = query.Include(j => j.Employer);

            if (employerId.HasValue)
            {
                query = query.Where(j => j.EmployerId == employerId.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(j =>
                    j.Title.ToLower().Contains(kw) ||
                    j.Description.ToLower().Contains(kw) ||
                    j.Requirements.ToLower().Contains(kw));
            }

            if (!string.IsNullOrWhiteSpace(location))
                query = query.Where(j => j.Location.ToLower().Contains(location.Trim().ToLower()));

            if (salaryMin.HasValue) query = query.Where(j => j.SalaryTo >= salaryMin);
            if (salaryMax.HasValue) query = query.Where(j => j.SalaryFrom <= salaryMax);

            if (!string.IsNullOrWhiteSpace(jobType)) query = query.Where(j => j.JobType == jobType);
            if (!string.IsNullOrWhiteSpace(experienceLevel)) query = query.Where(j => j.ExperienceLevel == experienceLevel);

            query = sort?.ToLower() switch
            {
                "salary_desc" => query.OrderByDescending(j => j.SalaryTo),
                "views_desc" => query.OrderByDescending(j => j.Views),
                _ => query.OrderByDescending(j => j.CreatedAt),
            };

            var total = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(j => new JobListDto
                {
                    Id = j.Id,
                    Title = j.Title ?? "",
                    CompanyName = j.Employer != null ? j.Employer.CompanyName ?? "Công ty chưa cập nhật" : "Công ty chưa cập nhật",
                    CompanyLogo = j.Employer != null ? MediaPathHelper.Normalize(j.Employer.CompanyLogo) : null,
                    SalaryFrom = j.SalaryFrom > 0 ? j.SalaryFrom : null,
                    SalaryTo = j.SalaryTo > 0 ? j.SalaryTo : null,
                    Location = j.Location ?? "",
                    JobType = j.JobType ?? "",
                    ExperienceLevel = j.ExperienceLevel ?? "",
                    Deadline = j.Deadline,
                    Views = j.Views,
                    CreatedAt = j.CreatedAt
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<JobListDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách việc làm thành công",
                Data = new PagedResult<JobListDto>(items, total, page, pageSize)
            };
        }

        public async Task<ApiResponse<JobDetailDto>> GetJobDetailAsync(int jobId)
        {
            var job = await _context.Jobs
                .Include(j => j.Employer)
                .FirstOrDefaultAsync(j => j.Id == jobId && j.Status == "Approved" && j.IsActive);

            if (job == null)
                return new ApiResponse<JobDetailDto> { StatusCode = 404, Success = false, Message = "Không tìm thấy việc làm hoặc đã hết hạn" };

            job.Views++;
            await _context.SaveChangesAsync();

            var dto = MapToJobDetailDto(job);
            return new ApiResponse<JobDetailDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy chi tiết thành công",
                Data = dto
            };
        }

        // ──────────────────── CANDIDATE APIs ────────────────────

        public async Task<ApiResponse<JobApplicationDto>> ApplyJobAsync(
            int jobId,
            int candidateProfileId,
            int? cvId = null,
            string? coverLetter = null)
        {
            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null || job.Status != "Approved" || !job.IsActive)
                return new ApiResponse<JobApplicationDto> { StatusCode = 400, Success = false, Message = "Việc làm không tồn tại hoặc đã hết hạn" };

            var alreadyApplied = await _context.JobApplications
                .AnyAsync(a => a.JobId == jobId && a.CandidateProfileId == candidateProfileId);

            if (alreadyApplied)
                return new ApiResponse<JobApplicationDto> { StatusCode = 400, Success = false, Message = "Bạn đã ứng tuyển vị trí này rồi" };

            var application = new JobApplication
            {
                JobId = jobId,
                CandidateProfileId = candidateProfileId,
                CVId = cvId,
                CoverLetter = coverLetter,
                Status = "Pending",
                AppliedDate = DateTime.UtcNow
            };

            _context.JobApplications.Add(application);
            await _context.SaveChangesAsync();

            var employerUserId = await _context.Employers
                .Where(e => e.Id == job.EmployerId)
                .Select(e => e.UserId)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrWhiteSpace(employerUserId))
            {
                await _notificationService.CreateAsync(
                    employerUserId,
                    "Co ung vien moi ung tuyen",
                    $"Tin '{job.Title}' vua co them 1 don ung tuyen moi.",
                    "Application",
                    $"/employer/jobs/applicants/{jobId}");
            }

            var dto = new JobApplicationDto
            {
                Id = application.Id,
                JobId = jobId,
                JobTitle = job.Title ?? "",
                CompanyName = (await _context.Employers.FindAsync(job.EmployerId))?.CompanyName ?? "",
                Status = application.Status,
                AppliedDate = application.AppliedDate
            };

            return new ApiResponse<JobApplicationDto>
            {
                StatusCode = 201,
                Success = true,
                Message = "Ứng tuyển thành công",
                Data = dto
            };
        }

        public async Task<ApiResponse<PagedResult<JobApplicationDto>>> GetMyApplicationsAsync(
            int candidateId,
            string? status = null,
            int page = 1,
            int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = _context.JobApplications
                .Where(a => a.CandidateProfileId == candidateId);

            query = query.Include(a => a.Job).ThenInclude(j => j.Employer);
            query = query.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(a => a.AppliedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new JobApplicationDto
                {
                    Id = a.Id,
                    JobId = a.JobId,
                    JobTitle = a.Job != null ? a.Job.Title : "",
                    CompanyName = a.Job != null && a.Job.Employer != null ? a.Job.Employer.CompanyName ?? "" : "",
                    CompanyLogo = a.Job != null && a.Job.Employer != null ? MediaPathHelper.Normalize(a.Job.Employer.CompanyLogo) : null,
                    Status = a.Status ?? "",
                    AppliedDate = a.AppliedDate,
                    ReviewedDate = a.ReviewedDate,
                    Feedback = a.Feedback
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<JobApplicationDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách đơn ứng tuyển thành công",
                Data = new PagedResult<JobApplicationDto>(items, total, page, pageSize)
            };
        }

        public async Task<ApiResponse> SaveJobAsync(int jobId, int candidateProfileId)
        {
            var jobExists = await _context.Jobs.AnyAsync(j => j.Id == jobId && j.Status == "Approved" && j.IsActive);
            if (!jobExists) return new ApiResponse { StatusCode = 404, Success = false, Message = "Việc làm không tồn tại" };

            var alreadySaved = await _context.SavedJobs
                .AnyAsync(s => s.JobId == jobId && s.CandidateProfileId == candidateProfileId);

            if (alreadySaved)
                return new ApiResponse { StatusCode = 400, Success = false, Message = "Bạn đã lưu việc làm này rồi" };

            var saved = new SavedJob
            {
                JobId = jobId,
                CandidateProfileId = candidateProfileId
            };

            _context.SavedJobs.Add(saved);
            await _context.SaveChangesAsync();

            return new ApiResponse { StatusCode = 200, Success = true, Message = "Đã lưu việc làm" };
        }

        public async Task<ApiResponse> UnsaveJobAsync(int jobId, int candidateProfileId)
        {
            var saved = await _context.SavedJobs
                .FirstOrDefaultAsync(s => s.JobId == jobId && s.CandidateProfileId == candidateProfileId);

            if (saved == null)
                return new ApiResponse { StatusCode = 404, Success = false, Message = "Không tìm thấy việc làm đã lưu" };

            _context.SavedJobs.Remove(saved);
            await _context.SaveChangesAsync();

            return new ApiResponse { StatusCode = 200, Success = true, Message = "Đã bỏ lưu việc làm" };
        }

        public async Task<ApiResponse<PagedResult<JobListDto>>> GetSavedJobsAsync(
            int candidateProfileId,
            int page = 1,
            int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var query = _context.SavedJobs
                .Where(s => s.CandidateProfileId == candidateProfileId);

            query = query.Include(s => s.Job).ThenInclude(j => j.Employer);
            query = query.Where(s => s.Job.Status == "Approved" && s.Job.IsActive);

            var total = await query.CountAsync();

            var items = await query
                .Select(s => s.Job)
                .OrderByDescending(j => j.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(j => new JobListDto
                {
                    Id = j.Id,
                    Title = j.Title ?? "",
                    CompanyName = j.Employer != null ? j.Employer.CompanyName ?? "" : "",
                    CompanyLogo = j.Employer != null ? MediaPathHelper.Normalize(j.Employer.CompanyLogo) : null,
                    SalaryFrom = j.SalaryFrom,
                    SalaryTo = j.SalaryTo,
                    Location = j.Location ?? "",
                    JobType = j.JobType ?? "",
                    ExperienceLevel = j.ExperienceLevel ?? "",
                    Deadline = j.Deadline,
                    Views = j.Views,
                    CreatedAt = j.CreatedAt
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<JobListDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách việc làm đã lưu thành công",
                Data = new PagedResult<JobListDto>(items, total, page, pageSize)
            };
        }

        public async Task<ApiResponse<bool>> IsJobSavedAsync(int jobId, int candidateProfileId)
        {
            var isSaved = await _context.SavedJobs
                .AnyAsync(s => s.JobId == jobId && s.CandidateProfileId == candidateProfileId);

            return new ApiResponse<bool>
            {
                StatusCode = 200,
                Success = true,
                Message = "Kiểm tra thành công",
                Data = isSaved
            };
        }

        public async Task<ApiResponse<PagedResult<JobRecommendationDto>>> GetRecommendedJobsAsync(
            int candidateProfileId,
            int page = 1,
            int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var profile = await _context.CandidateProfiles.FindAsync(candidateProfileId);
            if (profile == null)
                return new ApiResponse<PagedResult<JobRecommendationDto>> { StatusCode = 404, Success = false, Message = "Không tìm thấy profile" };

            var query = _context.Jobs
                .Where(j => j.IsActive && j.Deadline >= DateTime.UtcNow.Date);

            query = query.Include(j => j.Employer);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(j => j.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(j => new JobRecommendationDto
                {
                    Id = j.Id,
                    Title = j.Title ?? "",
                    CompanyName = j.Employer != null ? j.Employer.CompanyName ?? "" : "",
                    SalaryFrom = j.SalaryFrom,
                    SalaryTo = j.SalaryTo,
                    Location = j.Location ?? "",
                    JobType = j.JobType ?? "",
                    ExperienceLevel = j.ExperienceLevel ?? "",
                    Deadline = j.Deadline,
                    Views = j.Views,
                    CreatedAt = j.CreatedAt,
                    MatchScore = 75.0
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<JobRecommendationDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy gợi ý việc làm thành công",
                Data = new PagedResult<JobRecommendationDto>(items, total, page, pageSize)
            };
        }

        // ──────────────────── EMPLOYER APIs ────────────────────

        public async Task<ApiResponse<PagedResult<JobEmployerDto>>> GetEmployerJobsAsync(
            int employerId,
            string? status = null,
            int page = 1,
            int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Jobs
                .Where(j => j.EmployerId == employerId);

            if (status == "active") query = query.Where(j => j.Status == "Approved" && j.IsActive);
            if (status == "inactive") query = query.Where(j => j.Status != "Approved" || !j.IsActive);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(j => j.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(j => new JobEmployerDto
                {
                    Id = j.Id,
                    Title = j.Title ?? "",
                    Location = j.Location ?? "",
                    JobType = j.JobType ?? "",
                    Status = j.IsActive ? "Active" : "Inactive",
                    Views = j.Views,
                    ApplyCount = j.JobApplications.Count,
                    CreatedAt = j.CreatedAt,
                    Deadline = j.Deadline
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<JobEmployerDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách tin tuyển dụng thành công",
                Data = new PagedResult<JobEmployerDto>(items, total, page, pageSize)
            };
        }

        public async Task<ApiResponse<JobDetailDto>> CreateJobAsync(
            int employerId,
            JobCreateDto createDto)
        {
            var job = new Job
            {
                Title = createDto.Title ?? "",
                Description = createDto.Description ?? "",
                Requirements = createDto.Requirements ?? "",
                Benefits = createDto.Benefits ?? "",
                SalaryFrom = createDto.SalaryFrom,
                SalaryTo = createDto.SalaryTo,
                Location = createDto.Location ?? "",
                JobType = createDto.JobType ?? "",
                ExperienceLevel = createDto.ExperienceLevel ?? "",
                Deadline = createDto.Deadline,
                IsActive = createDto.IsActive,
                EmployerId = employerId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();

            return new ApiResponse<JobDetailDto>
            {
                StatusCode = 201,
                Success = true,
                Message = "Đăng tin thành công",
                Data = MapToJobDetailDto(job)
            };
        }

        public async Task<ApiResponse<JobDetailDto>> UpdateJobAsync(
            int jobId,
            int employerId,
            JobUpdateDto updateDto)
        {
            var job = await _context.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.EmployerId == employerId);
            if (job == null)
                return new ApiResponse<JobDetailDto> { StatusCode = 404, Success = false, Message = "Không tìm thấy tin tuyển dụng hoặc bạn không có quyền chỉnh sửa" };

            if (!string.IsNullOrEmpty(updateDto.Title)) job.Title = updateDto.Title;
            if (!string.IsNullOrEmpty(updateDto.Description)) job.Description = updateDto.Description;
            if (!string.IsNullOrEmpty(updateDto.Requirements)) job.Requirements = updateDto.Requirements;
            if (!string.IsNullOrEmpty(updateDto.Benefits)) job.Benefits = updateDto.Benefits;

            if (updateDto.SalaryFrom.HasValue) job.SalaryFrom = updateDto.SalaryFrom.Value;
            if (updateDto.SalaryTo.HasValue) job.SalaryTo = updateDto.SalaryTo.Value;

            if (!string.IsNullOrEmpty(updateDto.Location)) job.Location = updateDto.Location;
            if (!string.IsNullOrEmpty(updateDto.JobType)) job.JobType = updateDto.JobType;
            if (!string.IsNullOrEmpty(updateDto.ExperienceLevel)) job.ExperienceLevel = updateDto.ExperienceLevel;

            if (updateDto.Deadline.HasValue) job.Deadline = updateDto.Deadline.Value;
            if (updateDto.IsActive.HasValue) job.IsActive = updateDto.IsActive.Value;

            job.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new ApiResponse<JobDetailDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Cập nhật tin thành công",
                Data = MapToJobDetailDto(job)
            };
        }

        public async Task<ApiResponse> DeleteJobAsync(int jobId, int employerId)
        {
            var job = await _context.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.EmployerId == employerId);
            if (job == null)
                return new ApiResponse { StatusCode = 404, Success = false, Message = "Không tìm thấy tin hoặc không có quyền xóa" };

            job.IsActive = false;
            job.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new ApiResponse { StatusCode = 200, Success = true, Message = "Đã xóa tin tuyển dụng (ẩn)" };
        }

        public async Task<ApiResponse> ChangeJobStatusAsync(
            int jobId,
            int employerId,
            string newStatus)
        {
            var job = await _context.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.EmployerId == employerId);
            if (job == null)
                return new ApiResponse { StatusCode = 404, Success = false, Message = "Không tìm thấy tin" };

            bool isActive = newStatus.ToLower() switch
            {
                "active" => true,
                "inactive" or "expired" or "draft" => false,
                _ => job.IsActive
            };

            job.IsActive = isActive;
            job.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new ApiResponse { StatusCode = 200, Success = true, Message = $"Trạng thái tin đã cập nhật: {(isActive ? "Active" : "Inactive")}" };
        }

        public async Task<ApiResponse<PagedResult<JobApplicationDto>>> GetJobApplicantsAsync(
      int jobId,
      int employerId,
      string? status = null,
      string? sort = "applied_date_desc",
      int page = 1,
      int pageSize = 20)
        {
            // Kiểm tra quyền
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var hasPermission = await _context.Jobs.AnyAsync(j => j.Id == jobId && j.EmployerId == employerId);
            if (!hasPermission)
                return new ApiResponse<PagedResult<JobApplicationDto>>
                {
                    StatusCode = 403,
                    Success = false,
                    Message = "Bạn không có quyền xem ứng viên của tin này"
                };

            // Query dữ liệu
            var query = _context.JobApplications
                .Where(a => a.JobId == jobId)
                .Include(a => a.CandidateProfile)
                    .ThenInclude(cp => cp.User)
                .Include(a => a.CV)
                .AsNoTracking();

            // Lọc theo trạng thái
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status);

            var total = await query.CountAsync();

            // Sắp xếp
            query = sort?.ToLower() switch
            {
                "applied_date_asc" => query.OrderBy(a => a.AppliedDate),
                "name_asc" => query.OrderBy(a => a.CandidateProfile.FullName),
                "name_desc" => query.OrderByDescending(a => a.CandidateProfile.FullName),
                _ => query.OrderByDescending(a => a.AppliedDate)
            };

            // Phân trang và map dữ liệu
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new JobApplicationDto
                {
                    Id = a.Id,
                    JobId = a.JobId,
                    JobTitle = "",
                    CompanyName = "",

                    // Thông tin ứng viên
                    CandidateName = a.CandidateProfile != null && !string.IsNullOrEmpty(a.CandidateProfile.FullName)
                        ? a.CandidateProfile.FullName
                        : "Ứng viên",
                    CandidateEmail = a.CandidateProfile != null && a.CandidateProfile.User != null
                        ? a.CandidateProfile.User.Email ?? ""
                        : "",

                    // Thông tin CV
                    CVId = a.CV != null ? a.CV.Id : (int?)null,
                    CVFileName = a.CV != null ? a.CV.FileName : "",
                    CVFileUrl = a.CV != null ? a.CV.FileUrl : "",
                    CVFileSize = a.CV != null ? a.CV.FileSize : (long?)null,

                    // Thông tin ứng tuyển
                    CoverLetter = a.CoverLetter,
                    Status = a.Status ?? "Pending",
                    AppliedDate = a.AppliedDate,
                    ReviewedDate = a.ReviewedDate,
                    Feedback = a.Feedback
                })
                .ToListAsync();

            return new ApiResponse<PagedResult<JobApplicationDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách ứng viên thành công",
                Data = new PagedResult<JobApplicationDto>(items, total, page, pageSize)
            };
        }
        public async Task<ApiResponse> UpdateApplicationStatusAsync(
            int applicationId,
            int employerId,
            string newStatus,
            string? feedback = null)
        {
            var app = await _context.JobApplications
                .Include(a => a.Job)
                .Include(a => a.CandidateProfile)
                .FirstOrDefaultAsync(a => a.Id == applicationId && a.Job.EmployerId == employerId);

            if (app == null)
                return new ApiResponse { StatusCode = 404, Success = false, Message = "Không tìm thấy đơn ứng tuyển hoặc không có quyền cập nhật" };

            app.Status = newStatus;
            app.ReviewedDate = DateTime.UtcNow;
            app.Feedback = feedback;

            await _context.SaveChangesAsync();
            var jobTitle = app.Job?.Title ?? "vi tri ung tuyen";
            await _notificationService.CreateAsync(
                app.CandidateProfile.UserId,
                "Trang thai ho so da thay doi",
                $"Ho so ung tuyen cho '{jobTitle}' da duoc cap nhat thanh '{newStatus}'.",
                "ApplicationStatus",
                "/candidate/applications");

            return new ApiResponse { StatusCode = 200, Success = true, Message = $"Đã cập nhật trạng thái đơn ứng tuyển thành: {newStatus}" };
        }

        public async Task IncrementJobViewsAsync(int jobId)
        {
            var job = await _context.Jobs.FindAsync(jobId);
            if (job != null)
            {
                job.Views++;
                await _context.SaveChangesAsync();
            }
        }

        private JobDetailDto MapToJobDetailDto(Job job)
        {
            return new JobDetailDto
            {
                Id = job.Id,
                Title = job.Title ?? "",
                Description = job.Description ?? "",
                Requirements = job.Requirements ?? "",
                Benefits = job.Benefits ?? "",
                SalaryFrom = job.SalaryFrom,
                SalaryTo = job.SalaryTo,
                Location = job.Location ?? "",
                CompanyLogo = job.Employer != null ? MediaPathHelper.Normalize(job.Employer.CompanyLogo) : null,
                JobType = job.JobType ?? "",
                ExperienceLevel = job.ExperienceLevel ?? "",
                Deadline = job.Deadline,
                CompanyName = job.Employer != null ? job.Employer.CompanyName ?? "Chưa cập nhật" : "Chưa cập nhật",
                Views = job.Views,
                CreatedAt = job.CreatedAt,
                EmployerId = job.EmployerId,
                IsActive = job.IsActive
            };
        }

        public Task<ApiResponse<JobApplicationDetailDto>> GetApplicationDetailAsync(int applicationId, int employerId)
        {
            throw new NotImplementedException();
        }
    }
}
