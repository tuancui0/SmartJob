using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using api.DTOs.CV;
using api.Interfaces;
using api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using api.Data;
using api.Helpers;
using api.Services;

namespace api.Controllers
{
    [ApiController]
    [Route("api/cv")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(CvUploadedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
    public class CVController : ControllerBase
    {
        private readonly ICvService _cvService;
        private readonly ILogger<CVController> _logger;
        private readonly ApplicationDBContext _context;
        private readonly CvAIMatchingService _aiMatchingService;

        public CVController(
            ICvService cvService,
            ILogger<CVController> logger,
            ApplicationDBContext context,
            CvAIMatchingService aiMatchingService)
        {
            _cvService = cvService ?? throw new ArgumentNullException(nameof(cvService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _aiMatchingService = aiMatchingService ?? throw new ArgumentNullException(nameof(aiMatchingService));
        }

        // ==================== AI MATCHING ENDPOINTS ====================

        [HttpPost("{cvId}/match-with-job/{jobId}")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<ApiResponse<CvMatchResponse>>> MatchCvWithJob(int cvId, int jobId)
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new ApiResponse<object> { Success = false, Message = "Không tìm thấy thông tin profile" });
                }

                var result = await _aiMatchingService.MatchCvWithJobAsync(cvId, jobId, profileId);
                return Ok(new ApiResponse<CvMatchResponse>
                {
                    Success = true,
                    Data = result,
                    Message = "Phân tích thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error matching CV {CvId} with Job {JobId}", cvId, jobId);
                return StatusCode(500, new ApiResponse<object> { Success = false, Message = $"Có lỗi xảy ra khi phân tích: {ex.Message}" });
            }
        }

        [HttpPost("batch-match")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<ApiResponse<List<CvMatchResponse>>>> BatchMatch([FromBody] BatchMatchRequest request)
        {
            try
            {
                if (request == null || request.JobId <= 0)
                {
                    return BadRequest(new ApiResponse<object> { Success = false, Message = "JobId không hợp lệ" });
                }

                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new ApiResponse<object> { Success = false, Message = "Không tìm thấy thông tin profile" });
                }

                var results = await _aiMatchingService.BatchMatchCvsWithJobAsync(request.JobId, request.CvIds, profileId);
                return Ok(new ApiResponse<List<CvMatchResponse>>
                {
                    Success = true,
                    Data = results,
                    Message = $"Đã phân tích {results.Count} CV"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in batch match");
                return StatusCode(500, new ApiResponse<object> { Success = false, Message = $"Có lỗi xảy ra: {ex.Message}" });
            }
        }

        [HttpPost("test-ai")]
        [AllowAnonymous]
        public async Task<IActionResult> TestAi([FromBody] TestAiRequest request)
        {
            try
            {
                if (request == null || string.IsNullOrWhiteSpace(request.CvContent) || string.IsNullOrWhiteSpace(request.JobDescription))
                {
                    return BadRequest(new { success = false, error = "Vui lòng nhập đầy đủ CV content và Job description" });
                }

                var result = await _aiMatchingService.TestAiAsync(request.CvContent, request.JobDescription);
                return Ok(new { success = true, result });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Test AI error");
                return BadRequest(new { success = false, error = ex.Message });
            }
        }

        // ==================== CV CRUD ENDPOINTS ====================

        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<CvUploadedResponse>> UploadCv(
            IFormFile file,
            [FromForm] bool isDefault = false)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { Message = "Vui lòng chọn file CV" });
            }

            string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                ?? User.FindFirst("CandidateProfileId")?.Value
                                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                ?? User.FindFirst("sub")?.Value;

            if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
            {
                var claimsDebug = User.Claims
                    .Select(c => new { Type = c.Type, Value = c.Value })
                    .ToList();

                _logger.LogWarning("Không tìm thấy Profile ID trong token. Claims: {Claims}",
                    string.Join(", ", claimsDebug.Select(c => $"{c.Type}={c.Value}")));

                return Unauthorized(new
                {
                    Message = "Không tìm thấy thông tin profile trong token",
                    Detail = "Token thiếu claim ProfileId / CandidateProfileId / sub"
                });
            }

            try
            {
                var request = new UploadCvRequest { IsDefault = isDefault };
                var response = await _cvService.UploadCvAsync(file, request, profileId);

                _logger.LogInformation("Upload CV thành công - ProfileId: {ProfileId}, CV ID: {CvId}",
                    profileId, response.CvId);

                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Lỗi validate upload CV");
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi server khi upload CV - ProfileId: {ProfileId}", profileId);
                return StatusCode(500, new { Message = "Có lỗi xảy ra khi upload CV. Vui lòng thử lại sau." });
            }
        }

        [HttpGet]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<List<CvUploadedResponse>>> GetMyCvs()
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new { Message = "Không tìm thấy thông tin profile" });
                }

                var cvs = await _cvService.GetCvsByCandidateIdAsync(profileId);
                return Ok(cvs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách CV");
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }

        [HttpGet("{id}/content")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult> GetCvContent(int id)
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new { Message = "Không tìm thấy thông tin profile" });
                }

                var cv = await _context.CVs.FirstOrDefaultAsync(c => c.Id == id && c.CandidateProfileId == profileId);
                if (cv == null)
                {
                    return NotFound(new { Message = "Không tìm thấy CV" });
                }

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", cv.FileUrl.TrimStart('/'));
                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound(new { Message = "File CV không tồn tại" });
                }

                var htmlContent = await System.IO.File.ReadAllTextAsync(filePath);

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Data = new
                    {
                        htmlContent,
                        cv.FileName,
                        cv.IsDefault,
                        cv.FileSize,
                        cv.CreatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting CV content for {CvId}", id);
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult> DeleteCv(int id)
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new { Message = "Không tìm thấy thông tin profile" });
                }

                var result = await _cvService.DeleteCvAsync(id, profileId);

                if (!result)
                    return NotFound(new { Message = "Không tìm thấy CV" });

                return Ok(new { Message = "Xóa CV thành công" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa CV {CvId}", id);
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }

        [HttpGet("templates")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<List<CvTemplate>>> GetTemplates()
        {
            try
            {
                var templates = await _cvService.GetAllCvTemplatesAsync();
                return Ok(templates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách template");
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }

        [HttpPost("create-from-template")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<CvUploadedResponse>> CreateCvFromTemplate([FromBody] CreateCvFromTemplateRequest request)
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new { Message = "Không tìm thấy thông tin profile" });
                }

                var response = await _cvService.CreateCvFromTemplateAsync(request, profileId);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo CV từ template");
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }

        [HttpPut("{id}")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult<CvUploadedResponse>> UpdateCv(int id, [FromBody] UpdateCvRequest request)
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new { Message = "Không tìm thấy thông tin profile" });
                }

                var cv = await _context.CVs.FirstOrDefaultAsync(c => c.Id == id && c.CandidateProfileId == profileId);
                if (cv == null)
                {
                    return NotFound(new { Message = "Không tìm thấy CV" });
                }

                if (!string.IsNullOrEmpty(request.FileName))
                {
                    cv.FileName = request.FileName;
                }

                if (!string.IsNullOrEmpty(request.HtmlContent))
                {
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", cv.FileUrl.TrimStart('/'));
                    await System.IO.File.WriteAllTextAsync(filePath, request.HtmlContent);
                }

                if (request.IsDefault.HasValue && request.IsDefault.Value)
                {
                    var defaultCvs = await _context.CVs
                        .Where(c => c.CandidateProfileId == profileId && c.IsDefault && c.Id != id)
                        .ToListAsync();
                    foreach (var item in defaultCvs)
                    {
                        item.IsDefault = false;
                    }
                    cv.IsDefault = true;
                }
                else if (request.IsDefault.HasValue && !request.IsDefault.Value)
                {
                    cv.IsDefault = false;
                }

                cv.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Cập nhật CV thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi cập nhật CV {CvId}", id);
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }

        [HttpPost("{id}/set-default")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        public async Task<ActionResult> SetDefaultCv(int id)
        {
            try
            {
                string? profileIdStr = User.FindFirst("ProfileId")?.Value
                                    ?? User.FindFirst("CandidateProfileId")?.Value
                                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                    ?? User.FindFirst("sub")?.Value;

                if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
                {
                    return Unauthorized(new { Message = "Không tìm thấy thông tin profile" });
                }

                var result = await _cvService.SetDefaultCvAsync(id, profileId);

                if (!result)
                    return NotFound(new { Message = "Không tìm thấy CV" });

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Message = "Đặt CV mặc định thành công"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting default CV {CvId}", id);
                return StatusCode(500, new { Message = "Có lỗi xảy ra" });
            }
        }
        // Thêm vào cuối class CVController

        /// <summary>
        /// Tự động tìm công việc phù hợp nhất với CV trong toàn bộ database
        /// </summary>
        // [HttpPost("{cvId}/auto-match")]
        // [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
        // public async Task<ActionResult<ApiResponse<List<CvMatchResponse>>>> AutoMatchCvWithAllJobs(
        //     int cvId,
        //     [FromQuery] int topK = 5,
        //     [FromQuery] bool useOptimized = true)
        // {
        //     try
        //     {
        //         string? profileIdStr = User.FindFirst("ProfileId")?.Value
        //                             ?? User.FindFirst("CandidateProfileId")?.Value
        //                             ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        //                             ?? User.FindFirst("sub")?.Value;

        //         if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
        //         {
        //             return Unauthorized(new ApiResponse<object> { Success = false, Message = "Không tìm thấy thông tin profile" });
        //         }

        //         List<CvMatchResponse> results;

        //         if (useOptimized)
        //         {
        //             results = await _aiMatchingService.MatchCvWithAllJobsOptimizedAsync(cvId, profileId, topK);
        //         }
        //         else
        //         {
        //             results = await _aiMatchingService.MatchCvWithAllJobsAsync(cvId, profileId, topK);
        //         }

        //         return Ok(new ApiResponse<List<CvMatchResponse>>
        //         {
        //             Success = true,
        //             Data = results,
        //             Message = $"Đã tìm thấy {results.Count} công việc phù hợp"
        //         });
        //     }
        //     catch (Exception ex)
        //     {
        //         _logger.LogError(ex, "Error auto-matching CV {CvId}", cvId);
        //         return StatusCode(500, new ApiResponse<object> { Success = false, Message = $"Có lỗi xảy ra: {ex.Message}" });
        //     }
        // }
        [HttpPost("scan-and-match")]
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}", Roles = "Candidate")]
public async Task<ActionResult<ApiResponse<List<CvMatchResponse>>>> ScanAndMatch(
    int cvId, 
    [FromQuery] int topK = 5)
{
    try
    {
        string? profileIdStr = User.FindFirst("ProfileId")?.Value
                            ?? User.FindFirst("CandidateProfileId")?.Value
                            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrWhiteSpace(profileIdStr) || !int.TryParse(profileIdStr, out int profileId))
        {
            return Unauthorized(new ApiResponse<object> { Success = false, Message = "Không tìm thấy thông tin profile" });
        }

        var results = await _aiMatchingService.ScanAndMatchWithAllJobsAsync(cvId, profileId, topK);

        return Ok(new ApiResponse<List<CvMatchResponse>>
        {
            Success = true,
            Data = results,
            Message = $"Đã tìm thấy {results.Count} công việc phù hợp"
        });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error scanning CV {CvId}", cvId);
          return StatusCode(500, new ApiResponse<object> { Success = false, Message = $"Có lỗi xảy ra: {ex.Message}" });
    }}
    }

}