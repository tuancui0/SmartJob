// Controllers/AdminController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using api.Interfaces;
using api.DTOs.Admin;
using api.Helpers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using api.Models;

namespace api.Controllers
{
    [Route("api/admin")]
    [ApiController]
    [Produces("application/json")]
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Admin")]
    [ServiceFilter(typeof(FormatResponseFilter))]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
            => StatusCode(200, await _adminService.GetDashboardStatsAsync());   // Dùng StatusCode

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] AdminUserQueryParams query)
            => StatusCode(200, await _adminService.GetAllUsersAsync(query));

        [HttpGet("users/{userId}")]
        public async Task<IActionResult> GetUserDetail(string userId)
            => StatusCode(200, await _adminService.GetUserDetailAsync(userId));

        [HttpPut("users/{userId}/role")]
        public async Task<IActionResult> UpdateRole(string userId, [FromBody] AdminUpdateRoleRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Role))
                return BadRequest(new { Message = "Role không hợp lệ" });

            var result = await _adminService.UpdateUserRoleAsync(userId, request.Role);
            return StatusCode(result.StatusCode, result);   // ← Quan trọng
        }

        [HttpPut("users/{userId}/lockout")]
        public async Task<IActionResult> LockoutUser(string userId, [FromBody] bool lockout)
        {
            var result = await _adminService.LockoutUserAsync(userId, lockout);
            return StatusCode(result.StatusCode, result);
        }

        [HttpDelete("users/{userId}")]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var result = await _adminService.DeleteUserAsync(userId);
            return StatusCode(result.StatusCode, result);
        }

        // ============ JOB MANAGEMENT ============
        [HttpGet("jobs")]
        public async Task<IActionResult> GetJobs([FromQuery] AdminJobQueryParams query)
            => StatusCode(200, await _adminService.GetAllJobsAsync(query));

        [HttpPut("jobs/{jobId}/approve")]
        public async Task<IActionResult> ApproveJob(int jobId)
        {
            var result = await _adminService.ApproveJobAsync(jobId);
            return StatusCode(result.StatusCode, result);
        }

        [HttpDelete("jobs/{jobId}")]
        public async Task<IActionResult> DeleteJob(int jobId)
        {
            var result = await _adminService.DeleteJobAsync(jobId);
            return StatusCode(result.StatusCode, result);
        }

        [HttpGet("jobs/{jobId}/reports")]
        public async Task<IActionResult> GetJobReports(int jobId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
            => StatusCode(200, await _adminService.GetJobReportsAsync(jobId, page, pageSize));

        [HttpPut("reports/{reportId}/resolve")]
        public async Task<IActionResult> ResolveReport(int reportId, [FromBody] bool resolved)
        {
            var result = await _adminService.ResolveReportAsync(reportId, resolved);
            return StatusCode(result.StatusCode, result);
        }

        // ============ EMPLOYER MANAGEMENT ============
        [HttpGet("employers")]
        public async Task<IActionResult> GetEmployers([FromQuery] AdminEmployerQueryParams query)
            => StatusCode(200, await _adminService.GetAllEmployersAsync(query));

        // ============ CANDIDATE MANAGEMENT ============
        [HttpGet("candidates")]
        public async Task<IActionResult> GetCandidates([FromQuery] AdminCandidateQueryParams query)
            => StatusCode(200, await _adminService.GetAllCandidatesAsync(query));
    }
}