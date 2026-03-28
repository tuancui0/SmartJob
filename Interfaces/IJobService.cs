using System.Threading.Tasks;
using api.DTOs.Paging;
using api.Helpers;
using api.Models;
using api.DTOs.Job;
namespace api.Interfaces
{
    public interface IJobService
    {
        // === PHÍA ỨNG VIÊN (Candidate) ===

        /// <summary>
        /// Lấy danh sách việc làm công khai (có filter, sort, phân trang)
        /// </summary>
        Task<ApiResponse<PagedResult<JobListDto>>> GetPublicJobsAsync(
            string? keyword = null,
            string? location = null,
            decimal? salaryMin = null,
            decimal? salaryMax = null,
            string? jobType = null,
            string? experienceLevel = null,
            string? sort = "latest", // latest, salary_desc, views_desc...
            int page = 1,
            int pageSize = 20,
            int? employerId = null);

        /// <summary>
        /// Lấy chi tiết một việc làm công khai (tăng view nếu xem)
        /// </summary>
        Task<ApiResponse<JobDetailDto>> GetJobDetailAsync(int jobId);

        /// <summary>
        /// Ứng tuyển vào việc làm (One-click apply hoặc với cover letter)
        /// </summary>
        Task<ApiResponse<JobApplicationDto>> ApplyJobAsync(
            int jobId,
            int candidateProfileId,
            int? cvId = null,
            string? coverLetter = null);

        /// <summary>
        /// Lấy danh sách đơn ứng tuyển của ứng viên hiện tại
        /// </summary>
        Task<ApiResponse<PagedResult<JobApplicationDto>>> GetMyApplicationsAsync(
            int candidateId,
            string? status = null,
            int page = 1,
            int pageSize = 20);

        /// <summary>
        /// Lưu việc làm vào danh sách yêu thích
        /// </summary>
        Task<ApiResponse> SaveJobAsync(int jobId, int candidateProfileId);

        /// <summary>
        /// Bỏ lưu việc làm
        /// </summary>
        Task<ApiResponse> UnsaveJobAsync(int jobId, int candidateProfileId);

        /// <summary>
        /// Lấy danh sách việc làm đã lưu của ứng viên
        /// </summary>
        Task<ApiResponse<PagedResult<JobListDto>>> GetSavedJobsAsync(
            int candidateProfileId,
            int page = 1,
            int pageSize = 20);

        /// <summary>
        /// Kiểm tra xem ứng viên đã lưu job này chưa
        /// </summary>
        Task<ApiResponse<bool>> IsJobSavedAsync(int jobId, int candidateProfileId);

        /// <summary>
        /// Lấy danh sách việc làm gợi ý cá nhân hóa (dựa profile hoặc AI matching - phần này có thể mở rộng sau)
        /// </summary>
        Task<ApiResponse<PagedResult<JobRecommendationDto>>> GetRecommendedJobsAsync(
            int candidateProfileId,
            int page = 1,
            int pageSize = 10);


        // === PHÍA NHÀ TUYỂN DỤNG (Employer) ===

        /// <summary>
        /// Lấy danh sách tin tuyển dụng của công ty (có filter trạng thái)
        /// </summary>
        Task<ApiResponse<PagedResult<JobEmployerDto>>> GetEmployerJobsAsync(
            int employerId,
            string? status = null, // active, draft, expired...
            int page = 1,
            int pageSize = 10);

        /// <summary>
        /// Tạo tin tuyển dụng mới
        /// </summary>
        Task<ApiResponse<JobDetailDto>> CreateJobAsync(
            int employerId,
            JobCreateDto createDto);

        /// <summary>
        /// Cập nhật tin tuyển dụng (toàn bộ hoặc partial)
        /// </summary>
        Task<ApiResponse<JobDetailDto>> UpdateJobAsync(
            int jobId,
            int employerId,
            JobUpdateDto updateDto);

        /// <summary>
        /// Xóa / ẩn tin tuyển dụng
        /// </summary>
        Task<ApiResponse> DeleteJobAsync(int jobId, int employerId);

        /// <summary>
        /// Thay đổi trạng thái tin (active ↔ draft ↔ expired...)
        /// </summary>
        Task<ApiResponse> ChangeJobStatusAsync(
            int jobId,
            int employerId,
            string newStatus); // "active", "draft", "expired"

        /// <summary>
        /// Lấy danh sách ứng viên apply vào job cụ thể (của employer)
        /// </summary>
        Task<ApiResponse<PagedResult<JobApplicationDto>>> GetJobApplicantsAsync(
            int jobId,
            int employerId,
            string? status = null,
            string? sort = "applied_date_desc", // match_score_desc, applied_date_desc...
            int page = 1,
            int pageSize = 20);

        /// <summary>
        /// Xem chi tiết một đơn ứng tuyển (của employer)
        /// </summary>
        Task<ApiResponse<JobApplicationDetailDto>> GetApplicationDetailAsync(
            int applicationId,
            int employerId);

        /// <summary>
        /// Cập nhật trạng thái đơn ứng tuyển (Reviewed, Interviewed, Accepted, Rejected...)
        /// </summary>
        Task<ApiResponse> UpdateApplicationStatusAsync(
            int applicationId,
            int employerId,
            string newStatus,
            string? feedback = null);

        /// <summary>
        /// Tăng view cho job (gọi khi candidate xem chi tiết)
        /// </summary>
        Task IncrementJobViewsAsync(int jobId);

    }
}