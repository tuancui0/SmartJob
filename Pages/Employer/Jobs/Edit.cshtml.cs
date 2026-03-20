using api.DTOs.Job;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace api.Pages.Employer.Jobs
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
               Roles = "Employer")]
    public class EditModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<EditModel> _logger;

        public EditModel(JobService jobService, ILogger<EditModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        [BindProperty]
        public JobUpdateDto Job { get; set; } = new();

        public string ErrorMessage { get; set; } = string.Empty;

        public List<string> JobTypes { get; set; } = new()
        {
            "Full-time", "Part-time", "Contract", "Internship", "Remote", "Hybrid", "Freelance"
        };

        public List<string> ExperienceLevels { get; set; } = new()
        {
            "Entry", "Junior", "Mid-level", "Senior", "Lead", "Manager", "Director"
        };

        public async Task<IActionResult> OnGetAsync(int id)
        {
            try
            {
                _logger.LogInformation("Loading job {JobId} for editing", id);

                // Gọi API lấy chi tiết job
                var response = await _jobService.GetJobDetailAsync(id);

                if (response.Success && response.Data != null)
                {
                    // Map dữ liệu từ JobDetailDto sang JobUpdateDto
                    Job.Id = response.Data.Id;
                    Job.Title = response.Data.Title;
                    Job.Description = response.Data.Description;
                    Job.Requirements = response.Data.Requirements;
                    Job.Benefits = response.Data.Benefits;
                    Job.SalaryFrom = response.Data.SalaryFrom;
                    Job.SalaryTo = response.Data.SalaryTo;
                    Job.Location = response.Data.Location;
                    Job.JobType = response.Data.JobType;
                    Job.ExperienceLevel = response.Data.ExperienceLevel;
                    Job.Deadline = response.Data.Deadline;
                    Job.IsActive = response.Data.IsActive;

                    _logger.LogInformation("Loaded job {JobId} successfully", id);
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải thông tin công việc";
                    _logger.LogWarning("Failed to load job {JobId}: {Message}", id, ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading job {JobId} for editing", id);
                ErrorMessage = "Có lỗi xảy ra khi tải thông tin công việc";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            _logger.LogInformation("========== EDIT JOB POST ==========");
            _logger.LogInformation("Job.Id received: {JobId}", Job.Id);
            _logger.LogInformation("Job.Title: {Title}", Job.Title);

            // Log tất cả lỗi ModelState
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage);

                _logger.LogWarning("ModelState errors: {Errors}", string.Join(", ", errors));
                return Page();
            }

            try
            {
                var response = await _jobService.UpdateJobAsync(Job.Id, Job);

                if (response.Success)
                {
                    TempData["SuccessMessage"] = "Cập nhật thành công!";
                    return RedirectToPage("/Index");
                }

                ErrorMessage = response.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating job");
                ErrorMessage = "Có lỗi xảy ra";
            }

            return Page();
        }
    }
}