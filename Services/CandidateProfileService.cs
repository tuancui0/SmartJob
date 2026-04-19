using api.Data;
using api.DTOs.CandidateProfile;
using api.Helpers;
using api.Models;
using Microsoft.EntityFrameworkCore;
using api.Interfaces;
namespace api.Services
{
    public class CandidateProfileService : ICandidateProfileService
    {
        private readonly ApplicationDBContext _context;

        public CandidateProfileService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<ApiResponse<CandidateProfileDto>> GetByIdAsync(int id)
        {
            var profile = await _context.CandidateProfiles
                .FirstOrDefaultAsync(p => p.Id == id);

            if (profile == null)
            {
                return new ApiResponse<CandidateProfileDto>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy hồ sơ ứng viên",
                    Data = null!
                };
            }

            return new ApiResponse<CandidateProfileDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy hồ sơ thành công",
                Data = MapToDto(profile)
            };
        }
        public async Task<int> GetTotalCountAsync()
        {
            return await _context.CandidateProfiles.CountAsync();
        }
        public async Task<ApiResponse<CandidateProfileDto>> GetByUserIdAsync(string userId)
        {
            var profile = await _context.CandidateProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
            {
                return new ApiResponse<CandidateProfileDto>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy hồ sơ ứng viên cho user này",
                    Data = null!
                };
            }

            return new ApiResponse<CandidateProfileDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy hồ sơ thành công",
                Data = MapToDto(profile)
            };
        }

        public async Task<ApiResponse<IEnumerable<CandidateProfileDto>>> GetAllAsync()
        {
            var profiles = await _context.CandidateProfiles.ToListAsync();
            var dtos = profiles.Select(MapToDto);

            return new ApiResponse<IEnumerable<CandidateProfileDto>>
            {
                StatusCode = 200,
                Success = true,
                Message = "Lấy danh sách hồ sơ thành công",
                Data = dtos
            };
        }

        public async Task<ApiResponse<CandidateProfileDto>> CreateAsync(CreateCandidateProfileDto dto)
        {
            // Kiểm tra user tồn tại (tùy chọn)
            var userExists = await _context.Users.AnyAsync(u => u.Id == dto.UserId);
            if (!userExists)
            {
                return new ApiResponse<CandidateProfileDto>
                {
                    StatusCode = 400,
                    Success = false,
                    Message = "User không tồn tại",
                    Data = null!
                };
            }

            // Kiểm tra đã có profile chưa
            var existing = await _context.CandidateProfiles.AnyAsync(p => p.UserId == dto.UserId);
            if (existing)
            {
                return new ApiResponse<CandidateProfileDto>
                {
                    StatusCode = 409,
                    Success = false,
                    Message = "User đã có hồ sơ ứng viên",
                    Data = null!
                };
            }

            var profile = new CandidateProfile
            {
                UserId = dto.UserId,
                FullName = dto.FullName,
                PreferredLocation = dto.PreferredLocation,
                PreferredJobType = dto.PreferredJobType,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                Address = dto.Address,
                CareerObjective = dto.CareerObjective,
                ExperienceYears = dto.ExperienceYears,
                AvatarUrl = MediaPathHelper.Normalize(dto.AvatarUrl),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.CandidateProfiles.Add(profile);
            await _context.SaveChangesAsync();

            return new ApiResponse<CandidateProfileDto>
            {
                StatusCode = 201,
                Success = true,
                Message = "Tạo hồ sơ thành công",
                Data = MapToDto(profile)
            };
        }

        public async Task<ApiResponse<CandidateProfileDto>> UpdateAsync(int id, UpdateCandidateProfileDto dto)
        {
            var profile = await _context.CandidateProfiles.FindAsync(id);
            if (profile == null)
            {
                return new ApiResponse<CandidateProfileDto>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy hồ sơ",
                    Data = null!
                };
            }

            // CHỈ CẬP NHẬT KHI FIELD KHÔNG NULL
            if (dto.FullName != null) profile.FullName = dto.FullName;
            if (dto.PreferredLocation != null) profile.PreferredLocation = dto.PreferredLocation;
            if (dto.PreferredJobType != null) profile.PreferredJobType = dto.PreferredJobType;
            if (dto.DateOfBirth.HasValue) profile.DateOfBirth = dto.DateOfBirth;
            if (dto.Gender != null) profile.Gender = dto.Gender;
            if (dto.Address != null) profile.Address = dto.Address;
            if (dto.CareerObjective != null) profile.CareerObjective = dto.CareerObjective;
            if (dto.ExperienceYears.HasValue) profile.ExperienceYears = dto.ExperienceYears.Value;
            if (dto.AvatarUrl != null) profile.AvatarUrl = MediaPathHelper.Normalize(dto.AvatarUrl);

            profile.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new ApiResponse<CandidateProfileDto>
            {
                StatusCode = 200,
                Success = true,
                Message = "Cập nhật hồ sơ thành công",
                Data = MapToDto(profile)
            };
        }
        public async Task<ApiResponse<object>> DeleteAsync(int id)
        {
            var profile = await _context.CandidateProfiles.FindAsync(id);
            if (profile == null)
            {
                return new ApiResponse<object>
                {
                    StatusCode = 404,
                    Success = false,
                    Message = "Không tìm thấy hồ sơ",
                    Data = null!
                };
            }

            _context.CandidateProfiles.Remove(profile);
            await _context.SaveChangesAsync();

            return new ApiResponse<object>
            {
                StatusCode = 200,
                Success = true,
                Message = "Xóa hồ sơ thành công",
                Data = null!
            };
        }

        private CandidateProfileDto MapToDto(CandidateProfile profile)
        {
            return new CandidateProfileDto
            {
                Id = profile.Id,
                UserId = profile.UserId,
                FullName = profile.FullName,
                PreferredLocation = profile.PreferredLocation,
                PreferredJobType = profile.PreferredJobType,
                DateOfBirth = profile.DateOfBirth,
                Gender = profile.Gender,
                Address = profile.Address,
                CareerObjective = profile.CareerObjective,
                ExperienceYears = profile.ExperienceYears,
                AvatarUrl = MediaPathHelper.Normalize(profile.AvatarUrl),
                CreatedAt = profile.CreatedAt,
                UpdatedAt = profile.UpdatedAt
            };
        }
    }
}
