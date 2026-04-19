using api.Data;
using api.DTOs.Employer;
using api.DTOs.Paging;
using api.Helpers;
using api.Models;
using Microsoft.EntityFrameworkCore;
using api.Interfaces;
using Microsoft.Extensions.Logging;
namespace api.Services
{
    public class EmployerService : IEmployerService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<EmployerService> _logger;
        public EmployerService(ApplicationDBContext context, ILogger<EmployerService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<ApiResponse<EmployerDto>> GetByIdAsync(int id)
        {
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.Id == id);

            if (employer == null)
            {
                return new ApiResponse<EmployerDto>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy thông tin nhà tuyển dụng",
                    Data = null!
                };
            }

            return new ApiResponse<EmployerDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy thông tin thành công",
                Data = MapToDto(employer)
            };
        }
        public async Task<List<EmployerDto>> GetTopEmployersAsync(int count)
        {
            try
            {
                var employers = await _context.Employers
                    .Include(e => e.Jobs)
                    .Where(e => e.Jobs.Any(j => j.Status == "Approved" && j.IsActive))
                    .OrderByDescending(e => e.Jobs.Count(j => j.Status == "Approved" && j.IsActive))
                    .Take(count)
                    .Select(e => new EmployerDto
                    {
                        Id = e.Id,
                        UserId = e.UserId,
                        CompanyName = e.CompanyName,
                        CompanyLogo = MediaPathHelper.Normalize(e.CompanyLogo),
                        CompanyAddress = e.CompanyAddress,
                        Website = e.Website,
                        Description = e.Description,
                        TaxCode = e.TaxCode,
                        CreatedAt = e.CreatedAt,
                        UpdatedAt = e.UpdatedAt,
                        TotalJobs = e.Jobs.Count(j => j.Status == "Approved" && j.IsActive)    // Sửa lỗi này
                    })
                    .ToListAsync();

                return employers;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top employers");
                return new List<EmployerDto>();
            }
        }
        public async Task<ApiResponse<EmployerDto>> GetByUserIdAsync(string userId)
        {
            var employer = await _context.Employers.FirstOrDefaultAsync(e => e.UserId == userId);

            if (employer == null)
            {
                return new ApiResponse<EmployerDto>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy thông tin nhà tuyển dụng cho user này",
                    Data = null!
                };
            }

            return new ApiResponse<EmployerDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy thông tin thành công",
                Data = MapToDto(employer)
            };
        }

        public async Task<ApiResponse<PagedResult<EmployerDto>>> GetAllAsync(string? search = null, int page = 1, int pageSize = 12)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 12;
            if (pageSize > 100) pageSize = 100;

            var query = _context.Employers
                .AsNoTracking()
                .Include(e => e.Jobs)
                .Where(e => e.Jobs.Any(j => j.Status == "Approved" && j.IsActive))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var keyword = search.Trim().ToLower();
                query = query.Where(e => e.CompanyName.ToLower().Contains(keyword));
            }

            var totalCount = await query.CountAsync();

            var employers = await query
                .OrderByDescending(e => e.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var dtos = employers.Select(e =>
            {
                var dto = MapToDto(e);
                dto.TotalJobs = e.Jobs.Count(j => j.Status == "Approved" && j.IsActive);
                return dto;
            }).ToList();

            return new ApiResponse<PagedResult<EmployerDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lay danh sach nha tuyen dung thanh cong",
                Data = new PagedResult<EmployerDto>(dtos, totalCount, page, pageSize)
            };
        }

        public async Task<ApiResponse<EmployerDto>> CreateAsync(CreateEmployerDto dto)
        {
            // Kiểm tra user tồn tại
            var userExists = await _context.Users.AnyAsync(u => u.Id == dto.UserId);
            if (!userExists)
            {
                return new ApiResponse<EmployerDto>
                {
                    StatusCode = 400,
                    Success = false,
                    Message = "User không tồn tại",
                    Data = null!
                };
            }

            // Kiểm tra đã có profile employer chưa
            var existing = await _context.Employers.AnyAsync(e => e.UserId == dto.UserId);
            if (existing)
            {
                return new ApiResponse<EmployerDto>
                {
                    StatusCode = 409,
                    Success = false,
                    Message = "User đã có thông tin nhà tuyển dụng",
                    Data = null!
                };
            }

            var employer = new Employer
            {
                UserId = dto.UserId,
                CompanyName = dto.CompanyName,
                CompanyLogo = MediaPathHelper.Normalize(dto.CompanyLogo),
                CompanyAddress = dto.CompanyAddress,
                Website = dto.Website,
                Description = dto.Description,
                TaxCode = dto.TaxCode,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Employers.Add(employer);
            await _context.SaveChangesAsync();

            return new ApiResponse<EmployerDto>
            {
                StatusCode = 201,
                Success = true,
                Message = "Tạo thông tin nhà tuyển dụng thành công",
                Data = MapToDto(employer)
            };
        }

        public async Task<ApiResponse<EmployerDto>> UpdateAsync(int id, UpdateEmployerDto dto)
        {
            var employer = await _context.Employers.FindAsync(id);
            if (employer == null)
            {
                return new ApiResponse<EmployerDto>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy thông tin nhà tuyển dụng",
                    Data = null!
                };
            }

            // Chỉ cập nhật các field có giá trị (không null và không rỗng)
            if (!string.IsNullOrWhiteSpace(dto.CompanyName))
                employer.CompanyName = dto.CompanyName;

            if (!string.IsNullOrWhiteSpace(dto.CompanyLogo))
                employer.CompanyLogo = MediaPathHelper.Normalize(dto.CompanyLogo);

            if (!string.IsNullOrWhiteSpace(dto.CompanyAddress))
                employer.CompanyAddress = dto.CompanyAddress;

            if (!string.IsNullOrWhiteSpace(dto.Website))
                employer.Website = dto.Website;

            if (!string.IsNullOrWhiteSpace(dto.Description))
                employer.Description = dto.Description;

            if (!string.IsNullOrWhiteSpace(dto.TaxCode))
                employer.TaxCode = dto.TaxCode;

            employer.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ApiResponse<EmployerDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Cập nhật thông tin nhà tuyển dụng thành công",
                Data = MapToDto(employer)
            };
        }

        public async Task<ApiResponse<object>> DeleteAsync(int id)
        {
            var employer = await _context.Employers.FindAsync(id);
            if (employer == null)
            {
                return new ApiResponse<object>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy thông tin nhà tuyển dụng",
                    Data = null!
                };
            }

            // Có thể thêm kiểm tra nếu có Job liên quan thì không cho xóa (tùy business rule)
            // Ví dụ: if (employer.Jobs.Any()) return Conflict("Không thể xóa vì có việc làm liên quan");

            _context.Employers.Remove(employer);
            await _context.SaveChangesAsync();

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Xóa thông tin nhà tuyển dụng thành công",
                Data = null!
            };
        }

        private EmployerDto MapToDto(Employer employer)
        {
            return new EmployerDto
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
                UpdatedAt = employer.UpdatedAt
            };
        }
    }
}
