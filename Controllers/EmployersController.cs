// Controllers/EmployersController.cs
using api.DTOs.Employer;
using api.Helpers;
using api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace api.Controllers
{
    [ApiController]
    [Route("api/employer")]
    public class EmployersController : ControllerBase
    {
        private readonly IEmployerService _service;
        private readonly IMapper _mapper;
        private readonly ILogger<EmployersController> _logger;

        private readonly ApplicationDBContext _context;

        public EmployersController(IEmployerService service, IMapper mapper, ApplicationDBContext context, ILogger<EmployersController> logger)
        {
            _service = service;
            _mapper = mapper;
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 12)
            => ToActionResult(await _service.GetAllAsync(search, page, pageSize));
        [HttpGet("{id:int}")] public async Task<IActionResult> GetById(int id) => ToActionResult(await _service.GetByIdAsync(id));
        [HttpGet("user/{userId}")] public async Task<IActionResult> GetByUserId(string userId) => ToActionResult(await _service.GetByUserIdAsync(userId));
        [HttpGet("top")]
        public async Task<IActionResult> GetTopEmployers([FromQuery] int count = 6)
        {
            var employers = await _service.GetTopEmployersAsync(count);
            return Ok(employers);
        }
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateEmployerDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelStateErrors());
            return ToActionResult(await _service.CreateAsync(dto));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateEmployerDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelStateErrors());
            return ToActionResult(await _service.UpdateAsync(id, dto));
        }

        [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) => ToActionResult(await _service.DeleteAsync(id));

        // Helpers giống trên
        private IActionResult ToActionResult<T>(ApiResponse<T> response) => StatusCode(response.StatusCode, response);

        private ApiResponse<object> ModelStateErrors()
        {
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
            return new ApiResponse<object> { StatusCode = 400, Success = false, Message = "Dữ liệu không hợp lệ", Errors = errors };
        }
        [HttpGet("current")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
           Roles = "Employer")]
        public async Task<IActionResult> GetCurrentEmployer()
        {
            try
            {
                // Lấy UserId từ claim - ƯU TIÊN LẤY "uid" TRƯỚC
                var userId = User.FindFirst("uid")?.Value
                          ?? User.FindFirst("ProfileId")?.Value
                          ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                _logger.LogInformation("Getting employer info for UserId: {UserId}", userId);

                // Log tất cả claims để debug
                _logger.LogInformation("All claims:");
                foreach (var claim in User.Claims)
                {
                    _logger.LogInformation("  {Type}: {Value}", claim.Type, claim.Value);
                }

                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("No user identifier found in claims");
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Không tìm thấy thông tin người dùng"
                    });
                }

                // Lấy employer từ database
                var employer = await _context.Employers
                    .Include(e => e.Jobs)
                    .FirstOrDefaultAsync(e => e.UserId == userId);

                if (employer == null)
                {
                    _logger.LogWarning("No employer found for UserId: {UserId}", userId);
                    return NotFound(new ApiResponse<object>
                    {
                        StatusCode = 404,
                        Success = false,
                        Message = "Không tìm thấy thông tin nhà tuyển dụng"
                    });
                }

                var response = new ApiResponse<EmployerDto>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Lấy thông tin nhà tuyển dụng thành công",
                    Data = new EmployerDto
                    {
                        Id = employer.Id,
                        UserId = employer.UserId,
                        CompanyName = employer.CompanyName,
                        CompanyLogo = MediaPathHelper.Normalize(employer.CompanyLogo),
                        CompanyAddress = employer.CompanyAddress,
                        Website = employer.Website,
                        Description = employer.Description,
                        TaxCode = employer.TaxCode,
                        CreatedAt = employer.CreatedAt,
                        UpdatedAt = employer.UpdatedAt,
                        TotalJobs = employer.Jobs?.Count(j => j.IsActive) ?? 0
                    }
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current employer");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi lấy thông tin nhà tuyển dụng"
                });
            }
        }
        [HttpPut("current")]
        [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
           Roles = "Employer")]
        public async Task<IActionResult> UpdateCurrentEmployer([FromBody] UpdateEmployerDto dto)
        {
            try
            {
                // Lấy UserId từ claim - giống như trong GetCurrentEmployer
                var userId = User.FindFirst("uid")?.Value
                          ?? User.FindFirst("ProfileId")?.Value
                          ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                _logger.LogInformation("Updating employer info for UserId: {UserId}", userId);

                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("No user identifier found in claims");
                    return Unauthorized(new ApiResponse<object>
                    {
                        StatusCode = 401,
                        Success = false,
                        Message = "Không tìm thấy thông tin người dùng"
                    });
                }

                // Lấy employer từ database
                var employer = await _context.Employers
                    .Include(e => e.Jobs)
                    .FirstOrDefaultAsync(e => e.UserId == userId);

                if (employer == null)
                {
                    _logger.LogWarning("No employer found for UserId: {UserId}", userId);
                    return NotFound(new ApiResponse<object>
                    {
                        StatusCode = 404,
                        Success = false,
                        Message = "Không tìm thấy thông tin nhà tuyển dụng"
                    });
                }

                // Chỉ cập nhật các field có giá trị (không null và không rỗng)
                bool hasChanges = false;

                if (!string.IsNullOrWhiteSpace(dto.CompanyName))
                {
                    employer.CompanyName = dto.CompanyName;
                    hasChanges = true;
                    _logger.LogInformation("Updated CompanyName to: {CompanyName}", dto.CompanyName);
                }

                if (!string.IsNullOrWhiteSpace(dto.CompanyLogo))
                {
                    employer.CompanyLogo = MediaPathHelper.Normalize(dto.CompanyLogo);
                    hasChanges = true;
                    _logger.LogInformation("Updated CompanyLogo");
                }

                if (!string.IsNullOrWhiteSpace(dto.CompanyAddress))
                {
                    employer.CompanyAddress = dto.CompanyAddress;
                    hasChanges = true;
                    _logger.LogInformation("Updated CompanyAddress to: {CompanyAddress}", dto.CompanyAddress);
                }

                if (!string.IsNullOrWhiteSpace(dto.Website))
                {
                    employer.Website = dto.Website;
                    hasChanges = true;
                    _logger.LogInformation("Updated Website to: {Website}", dto.Website);
                }

                if (!string.IsNullOrWhiteSpace(dto.Description))
                {
                    employer.Description = dto.Description;
                    hasChanges = true;
                    _logger.LogInformation("Updated Description");
                }

                if (!string.IsNullOrWhiteSpace(dto.TaxCode))
                {
                    employer.TaxCode = dto.TaxCode;
                    hasChanges = true;
                    _logger.LogInformation("Updated TaxCode to: {TaxCode}", dto.TaxCode);
                }

                if (!hasChanges)
                {
                    _logger.LogInformation("No changes detected in update request");
                    return Ok(new ApiResponse<EmployerDto>
                    {
                        StatusCode = 200,
                        Success = true,
                        Message = "Không có thay đổi nào được thực hiện",
                        Data = new EmployerDto
                        {
                            Id = employer.Id,
                            UserId = employer.UserId,
                            CompanyName = employer.CompanyName,
                            CompanyLogo = MediaPathHelper.Normalize(employer.CompanyLogo),
                            CompanyAddress = employer.CompanyAddress,
                            Website = employer.Website,
                            Description = employer.Description,
                            TaxCode = employer.TaxCode,
                            CreatedAt = employer.CreatedAt,
                            UpdatedAt = employer.UpdatedAt,
                            TotalJobs = employer.Jobs?.Count(j => j.IsActive) ?? 0
                        }
                    });
                }

                employer.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully updated employer profile for UserId: {UserId}", userId);

                var response = new ApiResponse<EmployerDto>
                {
                    StatusCode = 200,
                    Success = true,
                    Message = "Cập nhật thông tin nhà tuyển dụng thành công",
                    Data = new EmployerDto
                    {
                        Id = employer.Id,
                        UserId = employer.UserId,
                        CompanyName = employer.CompanyName,
                        CompanyLogo = MediaPathHelper.Normalize(employer.CompanyLogo),
                        CompanyAddress = employer.CompanyAddress,
                        Website = employer.Website,
                        Description = employer.Description,
                        TaxCode = employer.TaxCode,
                        CreatedAt = employer.CreatedAt,
                        UpdatedAt = employer.UpdatedAt,
                        TotalJobs = employer.Jobs?.Count(j => j.IsActive) ?? 0
                    }
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating current employer");
                return StatusCode(500, new ApiResponse<object>
                {
                    StatusCode = 500,
                    Success = false,
                    Message = "Có lỗi xảy ra khi cập nhật thông tin nhà tuyển dụng"
                });
            }
        }
    }
}
