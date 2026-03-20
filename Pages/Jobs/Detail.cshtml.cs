using api.DTOs.Job;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using api.DTOs.CV;
using System.Security.Claims; // THÊM DÒNG NÀY

namespace api.Pages.Jobs
{
    public class DetailModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<DetailModel> _logger;
        private readonly CvService _cvService;

        public DetailModel(JobService jobService, ILogger<DetailModel> logger, CvService cvService)
        {
            _jobService = jobService;
            _logger = logger;
            _cvService = cvService;
        }

        public JobDetailDto Job { get; set; } = new();
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsAuthenticated => User.Identity?.IsAuthenticated ?? false;
        public string UserRole => User.FindFirst(ClaimTypes.Role)?.Value ?? ""; // SỬA: dùng ClaimTypes.Role
        public bool IsSaved { get; set; }

        // THÊM PROPERTY NÀY
        public List<CvUploadedResponse> CVList { get; set; } = new();

        [BindProperty]
        public ApplyJobModel ApplyModel { get; set; } = new();

        public class ApplyJobModel
        {
            public int? CvId { get; set; }
            public string? CoverLetter { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                _logger.LogInformation("Loading job detail for ID: {JobId}", id);

                var response = await _jobService.GetJobDetailAsync(id);

                if (response.Success && response.Data != null)
                {
                    Job = response.Data;
                    _logger.LogInformation("Job loaded: {Title}", Job.Title);

                    // Kiểm tra job đã lưu chưa (nếu đã đăng nhập)
                    if (IsAuthenticated && UserRole == "Candidate")
                    {
                        var savedResponse = await _jobService.IsJobSavedAsync(id);
                        if (savedResponse.Success)
                        {
                            IsSaved = savedResponse.Data;
                        }

                        // Load danh sách CV của candidate - GỌI METHOD NÀY
                        await LoadCandidateCVs();
                    }

                    return Page();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không tìm thấy công việc";
                    _logger.LogWarning("Job not found: {JobId}", id);
                    return Page();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading job detail for ID: {JobId}", id);
                ErrorMessage = "Có lỗi xảy ra khi tải thông tin công việc";
                return Page();
            }
        }

        public async Task<IActionResult> OnPostApplyAsync(int id)
        {
            try
            {
                var response = await _jobService.ApplyJobAsync(id, ApplyModel.CvId, ApplyModel.CoverLetter);
                if (response.Success)
                {
                    TempData["SuccessMessage"] = "Ứng tuyển thành công!";
                    return RedirectToPage(new { id });
                }
                else
                {
                    ModelState.AddModelError(string.Empty, response.Message ?? "Ứng tuyển thất bại");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying for job {JobId}", id);
                ModelState.AddModelError(string.Empty, "Có lỗi xảy ra, vui lòng thử lại");
            }

            await OnGetAsync(id);
            return Page();
        }

        public async Task<IActionResult> OnPostSaveAsync(int id)
        {
            var response = await _jobService.SaveJobAsync(id);
            if (response.Success)
            {
                TempData["SuccessMessage"] = "Đã lưu việc làm";
            }
            else
            {
                TempData["ErrorMessage"] = response.Message ?? "Không thể lưu việc làm";
            }
            return RedirectToPage(new { id });
        }

        public async Task<IActionResult> OnPostUnsaveAsync(int id)
        {
            var response = await _jobService.UnsaveJobAsync(id);
            if (response.Success)
            {
                TempData["SuccessMessage"] = "Đã bỏ lưu việc làm";
            }
            else
            {
                TempData["ErrorMessage"] = response.Message ?? "Không thể bỏ lưu việc làm";
            }
            return RedirectToPage(new { id });
        }

        // Method load danh sách CV
        private async Task LoadCandidateCVs()
        {
            try
            {
                // TODO: Gọi API lấy danh sách CV của candidate
                // Tạm thời để dữ liệu mẫu test
                CVList = new List<CvUploadedResponse>
                {
                    new CvUploadedResponse { CvId = 1, FileName = "CV_NguyenVanA.pdf", FileSize = 1024, CreatedAt = DateTime.Now },
                    new CvUploadedResponse { CvId = 2, FileName = "CV_ChuyenNganh.docx", FileSize = 2048, CreatedAt = DateTime.Now.AddDays(-1) }
                };

                _logger.LogInformation("Loaded {Count} CVs", CVList.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading candidate CVs");
                CVList = new List<CvUploadedResponse>();
            }
        }
    }
}