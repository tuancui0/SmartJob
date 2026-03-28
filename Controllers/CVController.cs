using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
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

        public CVController(ICvService cvService, ILogger<CVController> logger, ApplicationDBContext context)
        {
            _cvService = cvService ?? throw new ArgumentNullException(nameof(cvService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _context = context;
        }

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

                // Đọc nội dung file HTML
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", cv.FileUrl.TrimStart('/'));
                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound(new { Message = "File CV không tồn tại" });
                }

                var htmlContent = await System.IO.File.ReadAllTextAsync(filePath);

                return Ok(new ApiResponse<object>
                {
                    Success = true,
                    Data = new { 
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

                // Cập nhật tên file
                if (!string.IsNullOrEmpty(request.FileName))
                {
                    cv.FileName = request.FileName;
                }

                // Cập nhật nội dung file HTML
                if (!string.IsNullOrEmpty(request.HtmlContent))
                {
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", cv.FileUrl.TrimStart('/'));
                    await System.IO.File.WriteAllTextAsync(filePath, request.HtmlContent);
                }

                // Cập nhật trạng thái mặc định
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
    }
}