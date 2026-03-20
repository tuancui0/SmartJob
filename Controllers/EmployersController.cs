// Controllers/EmployersController.cs
using api.DTOs.Employer;
using api.Helpers;
using api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using AutoMapper;

namespace api.Controllers
{
    [ApiController]
    [Route("api/employer")]
    public class EmployersController : ControllerBase
    {
        private readonly IEmployerService _service;
        private readonly IMapper _mapper;

        public EmployersController(IEmployerService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        [HttpGet] public async Task<IActionResult> GetAll() => ToActionResult(await _service.GetAllAsync());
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
    }
}