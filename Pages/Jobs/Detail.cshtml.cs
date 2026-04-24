using api.DTOs.Job;
using api.Services.Frontend;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using api.DTOs.CV;
using System.Security.Claims;
using api.DTOs.Employer;

// KHÔNG THÊM [Authorize] VÀO ĐÂY - Trang này cần công khai
namespace api.Pages.Jobs
{
    public class DetailModel : PageModel
    {
        private readonly EmployerService _employerService;
        private readonly JobService _jobService;
        private readonly ILogger<DetailModel> _logger;
        private readonly CvService _cvService;

        public DetailModel(JobService jobService, ILogger<DetailModel> logger, CvService cvService, EmployerService employerService)
        {
            _jobService = jobService;
            _logger = logger;
            _cvService = cvService;
            _employerService = employerService;
        }

        public JobDetailDto? Job { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public bool IsAuthenticated => User.Identity?.IsAuthenticated ?? false;
        public string UserRole => User.FindFirst(ClaimTypes.Role)?.Value ?? "";

        public bool IsSaved { get; set; }
        public bool HasApplied { get; set; }
        public bool IsOwnerEmployer { get; set; }

        // === Các property mới được thêm để fix lỗi Razor ===
        public bool IsExpired { get; set; }
        public decimal SalaryFrom { get; set; }
        public decimal SalaryTo { get; set; }

        // Debug properties
        public int? CurrentEmployerId { get; set; }
        public string? CurrentEmployerName { get; set; }
        public string? DebugMessage { get; set; }

        public List<CvUploadedResponse> CVList { get; set; } = new();

        [BindProperty]
        public ApplyJobModel ApplyModel { get; set; } = new();
        public List<CvUploadedResponse> CVs { get; set; } = new();
        public int JobId { get; set; }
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
JobId = id;
                var response = await _jobService.GetJobDetailAsync(id);

                if (response.Success && response.Data != null)
                {
                    Job = response.Data;
                    _logger.LogInformation("Job loaded: {Title}, EmployerId: {EmployerId}", Job.Title, Job.EmployerId);

                    // Tính toán các giá trị dùng trong Razor
                    IsExpired = Job.Deadline < DateTime.UtcNow;
                    SalaryFrom = Job.SalaryFrom ?? 0;
                    SalaryTo = Job.SalaryTo ?? 0;

                    // ========== KIỂM TRA QUYỀN EMPLOYER ==========
                    if (IsAuthenticated && UserRole == "Employer")
                    {
                        try
                        {
                            var currentEmployer = await _employerService.GetCurrentEmployerInfoAsync();

                            if (currentEmployer.Success && currentEmployer.Data != null)
                            {
                                CurrentEmployerId = currentEmployer.Data.Id;
                                CurrentEmployerName = currentEmployer.Data.CompanyName;
                                IsOwnerEmployer = Job.EmployerId == CurrentEmployerId;
                                DebugMessage = $"Current Employer: Id={CurrentEmployerId}, Name={CurrentEmployerName}, IsOwner={IsOwnerEmployer}";
                            }
                            else
                            {
                                DebugMessage = $"API failed: {currentEmployer.Message}";
                            }
                        }
                        catch (Exception ex)
                        {
                            DebugMessage = $"Error: {ex.Message}";
                        }
                    }

                    // ========== KIỂM TRA CHO CANDIDATE ==========
                    if (IsAuthenticated && UserRole == "Candidate")
                    {
                        var savedResponse = await _jobService.IsJobSavedAsync(id);
                        if (savedResponse.Success)
                        {
                            IsSaved = savedResponse.Data;
                        }

                        var appliedResponse = await _jobService.HasAppliedAsync(id);
                        if (appliedResponse.Success)
                        {
                            HasApplied = appliedResponse.Data;
                        }

                        await LoadCandidateCVs();
                        CVs = CVList;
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
            if (!IsAuthenticated)
            {
                return RedirectToPage("/Account/Login", new { returnUrl = $"/jobs/detail/{id}" });
            }

            if (UserRole != "Candidate")
            {
                TempData["ErrorMessage"] = "Chỉ ứng viên mới có thể ứng tuyển";
                return RedirectToPage(new { id });
            }

            if (!ApplyModel.CvId.HasValue)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn CV để ứng tuyển";
                return RedirectToPage(new { id });
            }

            try
            {
                _logger.LogInformation("Applying for job {JobId} with CV {CvId}", id, ApplyModel.CvId);

                var response = await _jobService.ApplyJobAsync(id, ApplyModel.CvId.Value, ApplyModel.CoverLetter);

                if (response.Success)
                {
                    _logger.LogInformation("Successfully applied for job {JobId}", id);
                    TempData["SuccessMessage"] = "Ứng tuyển thành công! Nhà tuyển dụng sẽ liên hệ với bạn.";
                }
                else
                {
                    _logger.LogWarning("Failed to apply for job {JobId}: {Message}", id, response.Message);
                    TempData["ErrorMessage"] = response.Message ?? "Ứng tuyển thất bại. Vui lòng thử lại.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying for job {JobId}", id);
                TempData["ErrorMessage"] = "Có lỗi xảy ra, vui lòng thử lại sau";
            }

            return RedirectToPage(new { id });
        }

        public async Task<IActionResult> OnPostSaveAsync(int id)
        {
            if (!IsAuthenticated || UserRole != "Candidate")
            {
                TempData["ErrorMessage"] = "Vui lòng đăng nhập với tài khoản ứng viên";
                return RedirectToPage(new { id });
            }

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

        private async Task LoadCandidateCVs()
        {
            try
            {
                var response = await _cvService.GetAllCvsAsync();
                if (response.Success && response.Data != null)
                {
                    CVList = response.Data;
                    _logger.LogInformation("Loaded {Count} CVs", CVList.Count);
                }
                else
                {
                    _logger.LogWarning("Failed to load CVs: {Message}", response.Message);
                    CVList = new List<CvUploadedResponse>();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading candidate CVs");
                CVList = new List<CvUploadedResponse>();
            }
        }
    }
}