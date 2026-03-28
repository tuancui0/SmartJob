using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using api.Interfaces;
using api.DTOs.CandidateProfile;
using api.Helpers;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/candidate-profiles")]
public class CandidateProfilesController : ControllerBase
{
    private readonly ICandidateProfileService _service;
    private readonly IMapper _mapper;

    public CandidateProfilesController(ICandidateProfileService service, IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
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