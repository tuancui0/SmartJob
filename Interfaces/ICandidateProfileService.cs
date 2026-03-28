// Services/Interfaces/ICandidateProfileService.cs
using api.DTOs.CandidateProfile;
using api.Helpers;

namespace api.Interfaces
{
    public interface ICandidateProfileService
    {
        Task<ApiResponse<CandidateProfileDto>> GetByIdAsync(int id);
        Task<ApiResponse<CandidateProfileDto>> GetByUserIdAsync(string userId);
        Task<ApiResponse<IEnumerable<CandidateProfileDto>>> GetAllAsync();
        Task<ApiResponse<CandidateProfileDto>> CreateAsync(CreateCandidateProfileDto dto);
        Task<ApiResponse<CandidateProfileDto>> UpdateAsync(int id, UpdateCandidateProfileDto dto);
        Task<ApiResponse<object>> DeleteAsync(int id);
        Task<int> GetTotalCountAsync();
    }
}