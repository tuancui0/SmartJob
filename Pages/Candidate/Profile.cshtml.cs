using api.DTOs.CandidateProfile;
using api.Services.Frontend;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace api.Pages.Candidate
{
    [Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{CookieAuthenticationDefaults.AuthenticationScheme}",
                       Roles = "Candidate")]
    public class ProfileModel : PageModel
    {
        private readonly CandidateService _candidateService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<ProfileModel> _logger;

        public ProfileModel(CandidateService candidateService, IWebHostEnvironment webHostEnvironment, ILogger<ProfileModel> logger)
        {
            _candidateService = candidateService;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
        }

        public CandidateProfileDto? Profile { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        [BindProperty]
        public UpdateCandidateProfileDto Input { get; set; } = new();

        [BindProperty]
        public IFormFile? AvatarFile { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var response = await _candidateService.GetCurrentCandidateProfileAsync();

                if (response.Success && response.Data != null)
                {
                    Profile = response.Data;

                    Input = new UpdateCandidateProfileDto
                    {
                        FullName = Profile.FullName,
                        PreferredLocation = Profile.PreferredLocation,
                        PreferredJobType = Profile.PreferredJobType,
                        DateOfBirth = Profile.DateOfBirth,
                        Gender = Profile.Gender,
                        Address = Profile.Address,
                        CareerObjective = Profile.CareerObjective,
                        ExperienceYears = Profile.ExperienceYears,
                        AvatarUrl = Profile.AvatarUrl
                    };
                }
                else
                {
                    ErrorMessage = response.Message ?? "Không thể tải thông tin hồ sơ";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading candidate profile");
                ErrorMessage = "Có lỗi xảy ra khi tải thông tin";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            try
            {
                _logger.LogInformation("=== OnPostAsync START ===");
                _logger.LogInformation("AvatarFile is null: {IsNull}", AvatarFile == null);

                if (AvatarFile != null && AvatarFile.Length > 0)
                {
                    _logger.LogInformation("AvatarFile Name: {FileName}, Size: {Size}",
                        AvatarFile.FileName, AvatarFile.Length);

                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    var fileExtension = Path.GetExtension(AvatarFile.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ErrorMessage = "Chỉ chấp nhận file ảnh (JPG, PNG, GIF, WEBP)";
                        return Page();
                    }

                    if (AvatarFile.Length > 2 * 1024 * 1024)
                    {
                        ErrorMessage = "Kích thước file không được vượt quá 2MB";
                        return Page();
                    }

                    var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "candidate-avatars");
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = $"{Guid.NewGuid()}_{AvatarFile.FileName}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await AvatarFile.CopyToAsync(fileStream);
                    }

                    Input.AvatarUrl = $"/uploads/candidate-avatars/{uniqueFileName}";
                    _logger.LogInformation("Avatar uploaded to: {AvatarUrl}", Input.AvatarUrl);
                }

                // Tạo DTO chỉ gửi các field có thay đổi
                var updateDto = new UpdateCandidateProfileDto();
                bool hasChanges = false;

                if (!string.IsNullOrWhiteSpace(Input.FullName) && Input.FullName != Profile?.FullName)
                {
                    updateDto.FullName = Input.FullName;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(Input.PreferredLocation) && Input.PreferredLocation != Profile?.PreferredLocation)
                {
                    updateDto.PreferredLocation = Input.PreferredLocation;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(Input.PreferredJobType) && Input.PreferredJobType != Profile?.PreferredJobType)
                {
                    updateDto.PreferredJobType = Input.PreferredJobType;
                    hasChanges = true;
                }

                if (Input.DateOfBirth.HasValue && Input.DateOfBirth != Profile?.DateOfBirth)
                {
                    updateDto.DateOfBirth = Input.DateOfBirth;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(Input.Gender) && Input.Gender != Profile?.Gender)
                {
                    updateDto.Gender = Input.Gender;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(Input.Address) && Input.Address != Profile?.Address)
                {
                    updateDto.Address = Input.Address;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(Input.CareerObjective) && Input.CareerObjective != Profile?.CareerObjective)
                {
                    updateDto.CareerObjective = Input.CareerObjective;
                    hasChanges = true;
                }

                if (Input.ExperienceYears.HasValue && Input.ExperienceYears != Profile?.ExperienceYears)
                {
                    updateDto.ExperienceYears = Input.ExperienceYears;
                    hasChanges = true;
                }

                if (!string.IsNullOrWhiteSpace(Input.AvatarUrl) && Input.AvatarUrl != Profile?.AvatarUrl)
                {
                    updateDto.AvatarUrl = Input.AvatarUrl;
                    hasChanges = true;
                }

                if (!hasChanges)
                {
                    SuccessMessage = "Không có thay đổi nào được thực hiện";
                    return Page();
                }

                _logger.LogInformation("Sending update DTO: {@UpdateDto}", updateDto);

                var response = await _candidateService.UpdateCandidateProfileAsync(updateDto);

                if (response.Success && response.Data != null)
                {
                    SuccessMessage = "Cập nhật thông tin thành công!";
                    Profile = response.Data;

                    // Cập nhật lại Input với dữ liệu mới
                    Input = new UpdateCandidateProfileDto
                    {
                        FullName = Profile.FullName,
                        PreferredLocation = Profile.PreferredLocation,
                        PreferredJobType = Profile.PreferredJobType,
                        DateOfBirth = Profile.DateOfBirth,
                        Gender = Profile.Gender,
                        Address = Profile.Address,
                        CareerObjective = Profile.CareerObjective,
                        ExperienceYears = Profile.ExperienceYears,
                        AvatarUrl = Profile.AvatarUrl
                    };

                    ModelState.Clear();

                    // Reload lại trang để hiển thị ảnh mới
                    return RedirectToPage();
                }
                else
                {
                    ErrorMessage = response.Message ?? "Cập nhật thất bại";
                    _logger.LogError("Update failed: {Message}", response.Message);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating candidate profile");
                ErrorMessage = $"Có lỗi xảy ra: {ex.Message}";
            }

            return Page();
        }
    }
}