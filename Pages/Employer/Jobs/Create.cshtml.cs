using api.DTOs.Job;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Employer.Jobs
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                       Roles = "Employer")]
    public class CreateModel : PageModel
    {
        private readonly JobService _jobService;
        private readonly ILogger<CreateModel> _logger;

        public CreateModel(JobService jobService, ILogger<CreateModel> logger)
        {
            _jobService = jobService;
            _logger = logger;
        }

        [BindProperty]
        public JobCreateDto Job { get; set; } = new JobCreateDto
        {
            Deadline = DateTime.UtcNow.AddDays(30),
            IsActive = true,
            JobType = "Full-time",
            ExperienceLevel = "Mid-level"
        };

        public string ErrorMessage { get; set; } = string.Empty;

        public List<string> JobTypes { get; set; } = new()
        {
            "Full-time", "Part-time", "Contract", "Internship", "Remote", "Hybrid"
        };

        public List<string> ExperienceLevels { get; set; } = new()
        {
            "Entry", "Junior", "Mid-level", "Senior", "Lead", "Manager", "Director"
        };



        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Model state invalid when creating job");
                return Page();
            }

            try
            {
                _logger.LogInformation("Creating new job with title: {Title}", Job.Title);

                var response = await _jobService.CreateJobAsync(Job);

                if (response.Success)
                {
                    _logger.LogInformation("Job created successfully");
                    TempData["SuccessMessage"] = "Đăng tin tuyển dụng thành công!";
                    return RedirectToPage("/Index");
                }
                else
                {
                    ErrorMessage = response.Message ?? "Đăng tin thất bại. Vui lòng thử lại.";
                    _logger.LogWarning("Job creation failed: {Message}", ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo job mới");
                ErrorMessage = "Có lỗi xảy ra, vui lòng thử lại sau";
            }

            return Page();
        }
        public IActionResult OnGet()
        {
            // Log tất cả thông tin user
            Console.WriteLine("========== USER DEBUG ==========");
            Console.WriteLine($"IsAuthenticated: {User.Identity?.IsAuthenticated}");
            Console.WriteLine($"Name: {User.Identity?.Name}");
            Console.WriteLine($"AuthenticationType: {User.Identity?.AuthenticationType}");

            foreach (var claim in User.Claims)
            {
                Console.WriteLine($"Claim: {claim.Type} = {claim.Value}");
            }

            var roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(c => c.Value);
            Console.WriteLine($"Roles: {string.Join(", ", roles)}");
            Console.WriteLine("================================");

            // Nếu không có role Employer, redirect
            if (!roles.Contains("Employer"))
            {
                return RedirectToPage("/Account/AccessDenied");
            }

            return Page();
        }
    }
}