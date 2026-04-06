using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using api.Interfaces;
using api.DTOs.CandidateProfile;
using api.Helpers;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;

[ApiController]
[Route("api/candidate-profiles")]
public class CandidateProfilesController : ControllerBase
{
    private readonly ICandidateProfileService _service;
    private readonly IMapper _mapper;
    private readonly ILogger<CandidateProfilesController> _logger;
    public CandidateProfilesController(ICandidateProfileService service, IMapper mapper, ILogger<CandidateProfilesController> logger)
    {
        _service = service;
        _mapper = mapper;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => ToActionResult(await _service.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id) => ToActionResult(await _service.GetByIdAsync(id));

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetByUserId(string userId) => ToActionResult(await _service.GetByUserIdAsync(userId));

    [HttpGet("total-count")]
    [AllowAnonymous]
    public async Task<IActionResult> GetTotalCount()
    {
        try
        {
            var total = await _service.GetTotalCountAsync();
            return Ok(new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy tổng số ứng viên thành công",
                Data = new { TotalCandidates = total }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Có lỗi xảy ra khi lấy tổng số ứng viên"
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCandidateProfileDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelStateErrors());
        var response = await _service.CreateAsync(dto);
        return ToActionResult(response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCandidateProfileDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelStateErrors());

        var response = await _service.UpdateAsync(id, dto);
        return ToActionResult(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => ToActionResult(await _service.DeleteAsync(id));

    // Helper để return thống nhất
    private IActionResult ToActionResult<T>(ApiResponse<T> response)
    {
        return StatusCode(response.StatusCode, response);
    }
    [HttpGet("profile/current")]
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
               Roles = "Candidate")]
    public async Task<IActionResult> GetCurrentProfile()
    {
        var userId = User.FindFirst("uid")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var response = await _service.GetByUserIdAsync(userId);
        return Ok(response);
    }

    [HttpPut("profile/current")]
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
               Roles = "Candidate")]
    public async Task<IActionResult> UpdateCurrentProfile([FromBody] UpdateCandidateProfileDto dto)
    {
        try
        {
            _logger.LogInformation("UpdateCurrentProfile called");
            _logger.LogInformation("Received DTO: {@Dto}", dto);

            // Log ModelState errors
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                _logger.LogError("ModelState validation failed: {Errors}", string.Join(", ", errors));

                return BadRequest(new ApiResponse<object>
                {
                    StatusCode = 400,
                    Success = false,
                    Message = $"Dữ liệu không hợp lệ: {string.Join(", ", errors)}",
                    Errors = errors
                });
            }

            var userId = User.FindFirst("uid")?.Value
                      ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new ApiResponse<object>
                {
                    StatusCode = 401,
                    Success = false,
                    Message = "Không tìm thấy thông tin người dùng"
                });
            }

            var profile = await _service.GetByUserIdAsync(userId);
            if (!profile.Success || profile.Data == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy hồ sơ ứng viên"
                });
            }

            var response = await _service.UpdateAsync(profile.Data.Id, dto);

            _logger.LogInformation("Update response: {@Response}", response);

            return Ok(new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Success",
                Data = response
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UpdateCurrentProfile");
            return StatusCode(500, new ApiResponse<object>
            {
                StatusCode = 500,
                Success = false,
                Message = $"Có lỗi xảy ra: {ex.Message}"
            });
        }
    }
    private ApiResponse<object> ModelStateErrors()
    {
        var errors = ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .ToList();

        return new ApiResponse<object>
        {
            StatusCode = 400,
            Success = false,
            Message = "Dữ liệu không hợp lệ",
            Errors = errors
        };
    }
}