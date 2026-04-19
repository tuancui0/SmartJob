using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using api.DTOs.Job;
using api.DTOs.Paging;
using api.Helpers;
using api.Interfaces;
using api.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace api.Controllers
{
    [ApiController]
    [Route("api/job")]
    public class JobsController : ControllerBase
    {
        private readonly IJobService _jobService;
        private readonly ILogger<JobsController> _logger;
        private readonly ApplicationDBContext _context;

        public JobsController(IJobService jobService, ILogger<JobsController> logger, ApplicationDBContext context)
        {
            _jobService = jobService;
            _logger = logger;
            _context = context;
        }

        // Helper lấy ID từ token với validation - HỖ TRỢ CẢ JWT VÀ COOKIE
        private int GetCurrentCandidateProfileId()
        {
            _logger.LogInformation("Getting CandidateProfileId from claims");

            // Log tất cả claims để debug
            foreach (var claim in User.Claims)
            {
                _logger.LogDebug("Claim: {Type} = {Value}", claim.Type, claim.Value);
            }

            // Thử các claim khác nhau
            string? profileIdStr = User.FindFirst("CandidateProfileId")?.Value
                                ?? User.FindFirst("ProfileId")?.Value
                                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(profileIdStr) || !int.TryParse(profileIdStr, out int profileId) || profileId <= 0)
            {
                _logger.LogWarning("Could not find valid CandidateProfileId. Claims available: {Claims}",
                    string.Join(", ", User.Claims.Select(c => $"{c.Type}={c.Value}")));

                throw new ErrorException("Không tìm thấy thông tin profile ứng viên. Vui lòng đăng nhập lại.",
                    StatusCodes.Status401Unauthorized);
            }

            _logger.LogInformation("Found CandidateProfileId: {ProfileId}", profileId);
            return profileId;
        }

        private int GetCurrentEmployerId()
        {
            _logger.LogInformation("========== GET CURRENT EMPLOYER ID ==========");

            // Log tất cả claims để debug
            _logger.LogInformation("User claims:");
            foreach (var claim in User.Claims)
            {
                _logger.LogInformation("Claim: {Type} = {Value}", claim.Type, claim.Value);
            }

            // Thử các claim khác nhau
            string? employerIdStr = User.FindFirst("EmployerId")?.Value
                                ?? User.FindFirst("ProfileId")?.Value
                                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                ?? User.FindFirst("sub")?.Value;

            if (!string.IsNullOrEmpty(employerIdStr) && int.TryParse(employerIdStr, out int idFromClaim))
            {
                _logger.LogInformation("Found EmployerId from claim: {EmployerId}", idFromClaim);
                return idFromClaim;
            }

            // Nếu không có trong claim, query database
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? User.FindFirst("uid")?.Value
                         ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogError("No user identifier found in claims");
                throw new ErrorException("Không tìm thấy thông tin người dùng", StatusCodes.Status401Unauthorized);
            }

            _logger.LogInformation("Looking up EmployerId for UserId: {UserId}", userId);

            var employer = _context.Employers.FirstOrDefault(e => e.UserId == userId);
            if (employer == null)
            {
                _logger.LogError("No employer found for UserId: {UserId}", userId);
                throw new ErrorException("Không tìm thấy thông tin nhà tuyển dụng", StatusCodes.Status401Unauthorized);
            }

            _logger.LogInformation("Found EmployerId {EmployerId} for UserId {UserId}", employer.Id, userId);
            return employer.Id;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetPublicJobs(
            [FromQuery] string? keyword = null,
            [FromQuery] string? location = null,
            [FromQuery] decimal? salaryMin = null,
            [FromQuery] decimal? salaryMax = null,
            [FromQuery] string? jobType = null,
            [FromQuery] string? experienceLevel = null,
            [FromQuery] string? sort = "latest",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] int? employerId = null)
        {
            var response = await _jobService.GetPublicJobsAsync(
                keyword, location, salaryMin, salaryMax, jobType, experienceLevel, sort, page, pageSize, employerId);
            return StatusCode(response.StatusCode, response);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetJobDetail(int id)
        {
            var response = await _jobService.GetJobDetailAsync(id);
            return StatusCode(response.StatusCode, response);
        }

        [HttpPost("{id}/apply")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> ApplyJob(int id, [FromBody] ApplyJobRequestDto request)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.ApplyJobAsync(id, candidateId, request.CvId, request.CoverLetter);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpGet("my-applications")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> GetMyApplications(
            [FromQuery] string? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.GetMyApplicationsAsync(candidateId, status, page, pageSize);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpPost("{id}/save")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> SaveJob(int id)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.SaveJobAsync(id, candidateId);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpDelete("{id}/save")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> UnsaveJob(int id)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.UnsaveJobAsync(id, candidateId);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpPost("{id}/report")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> ReportJob(int id, [FromBody] api.DTOs.Admin.CreateJobReportDto request)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { Message = "Không thể xác định người dùng" });

                var report = new Models.JobReport
                {
                    UserId = userId,
                    JobId = id,
                    Reason = request.Reason,
                    Description = request.Description,
                    CreatedAt = DateTime.UtcNow
                };

                _context.JobReports.Add(report);
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Báo cáo đã được gửi thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reporting job");
                return StatusCode(500, new { Message = "Có lỗi xảy ra khi gửi báo cáo" });
            }
        }

        [HttpGet("saved")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                Roles = "Candidate")]
        public async Task<IActionResult> GetSavedJobs(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.GetSavedJobsAsync(candidateId, page, pageSize);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpGet("{id}/is-saved")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> IsJobSaved(int id)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.IsJobSavedAsync(id, candidateId);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }
        [HttpGet("{id}/has-applied")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> HasApplied(int id)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();

                var hasApplied = await _context.JobApplications
                    .AnyAsync(a => a.JobId == id && a.CandidateProfileId == candidateId);

                var status = await _context.JobApplications
                    .Where(a => a.JobId == id && a.CandidateProfileId == candidateId)
                    .Select(a => a.Status)
                    .FirstOrDefaultAsync();

                return Ok(new ApiResponse<object>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Kiểm tra thành công",
                    Data = new { HasApplied = hasApplied, Status = status ?? "" }
                });
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking applied status for job {JobId}", id);
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi kiểm tra trạng thái ứng tuyển"
                });
            }
        }
        [HttpGet("recommended")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Candidate")]
        public async Task<IActionResult> GetRecommendedJobs(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var candidateId = GetCurrentCandidateProfileId();
                var response = await _jobService.GetRecommendedJobsAsync(candidateId, page, pageSize);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        // ───────────────────────────────────────────────
        // PHÍA NHÀ TUYỂN DỤNG (chỉ Employer)
        // ───────────────────────────────────────────────

        [HttpGet("employer/my-jobs")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Employer")]
        public async Task<IActionResult> GetMyEmployerJobs(
            [FromQuery] string? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.GetEmployerJobsAsync(employerId, status, page, pageSize);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpPost("employer")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Employer")]
        public async Task<IActionResult> CreateJob([FromBody] JobCreateDto dto)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.CreateJobAsync(employerId, dto);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpPut("employer/{id}")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Employer")]
        public async Task<IActionResult> UpdateJob(int id, [FromBody] JobUpdateDto dto)
        {
            _logger.LogInformation("========== UPDATE JOB ==========");
            _logger.LogInformation("Job ID: {JobId}", id);
            _logger.LogInformation("Request: {@Dto}", dto);

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dữ liệu không hợp lệ",
                    Errors = errors
                });
            }

            try
            {
                var employerId = GetCurrentEmployerId();
                _logger.LogInformation("EmployerId: {EmployerId}", employerId);

                var response = await _jobService.UpdateJobAsync(id, employerId, dto);
                return Ok(response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating job {JobId}", id);
                return StatusCode(500, new ApiResponse<object>
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật công việc"
                });
            }
        }

        [HttpDelete("employer/{id}")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                   Roles = "Employer")]
        public async Task<IActionResult> DeleteJob(int id)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.DeleteJobAsync(id, employerId);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpPatch("employer/{id}/status")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                Roles = "Employer")]
        public async Task<IActionResult> ChangeJobStatus(int id, [FromBody] ChangeJobStatusDto dto)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.ChangeJobStatusAsync(id, employerId, dto.NewStatus);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpGet("employer/{id}/applicants")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                Roles = "Employer")]
        public async Task<IActionResult> GetJobApplicants(int id,
    [FromQuery] string? status = null,
    [FromQuery] string? sort = "applied_date_desc",
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.GetJobApplicantsAsync(id, employerId, status, sort, page, pageSize);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpGet("employer/applications/{applicationId}")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                Roles = "Employer")]
        public async Task<IActionResult> GetApplicationDetail(int applicationId)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.GetApplicationDetailAsync(applicationId, employerId);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

        [HttpPatch("employer/applications/{applicationId}/status")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                Roles = "Employer")]
        public async Task<IActionResult> UpdateApplicationStatus(int applicationId,
            [FromBody] UpdateApplicationStatusDto dto)
        {
            try
            {
                var employerId = GetCurrentEmployerId();
                var response = await _jobService.UpdateApplicationStatusAsync(
                    applicationId, employerId, dto.NewStatus, dto.Feedback);
                return StatusCode(response.StatusCode, response);
            }
            catch (ErrorException ex)
            {
                return StatusCode(ex.StatusCode, new { ex.Message });
            }
        }

    }
}