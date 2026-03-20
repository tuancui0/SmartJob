// DTOs/CandidateProfile/CreateCandidateProfileDto.cs
using System.ComponentModel.DataAnnotations;

namespace api.DTOs
{
    public class CreateCandidateProfileDto
    {
        [Required(ErrorMessage = "UserId là bắt buộc")]
        public string UserId { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Tên không được vượt quá 100 ký tự")]
        public string? FullName { get; set; }

        [StringLength(100, ErrorMessage = "Địa điểm ưu tiên không được vượt quá 100 ký tự")]
        public string? PreferredLocation { get; set; }

        [StringLength(50, ErrorMessage = "Loại công việc ưu tiên không được vượt quá 50 ký tự")]
        public string? PreferredJobType { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [StringLength(20, ErrorMessage = "Giới tính không được vượt quá 20 ký tự")]
        public string? Gender { get; set; }

        [StringLength(200, ErrorMessage = "Địa chỉ không được vượt quá 200 ký tự")]
        public string? Address { get; set; }

        public string? CareerObjective { get; set; }

        [Range(0, 50, ErrorMessage = "Số năm kinh nghiệm phải từ 0 đến 50")]
        public int ExperienceYears { get; set; } = 0;

        [Url(ErrorMessage = "Avatar URL không hợp lệ")]
        public string? AvatarUrl { get; set; }
    }
}