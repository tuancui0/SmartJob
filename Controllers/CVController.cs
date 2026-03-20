using System;
using System.Collections.Generic;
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

        public CVController(ICvService cvService, ILogger<CVController> logger)
        {
            _cvService = cvService ?? throw new ArgumentNullException(nameof(cvService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

            // Lấy Profile ID từ token (ưu tiên thứ tự hợp lý)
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
                    Detail = "Token thiếu claim ProfileId / CandidateProfileId / sub",
                    // AvailableClaims = claimsDebug  // chỉ bật ở môi trường dev nếu cần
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
    }
}