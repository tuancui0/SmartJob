using System.ComponentModel.DataAnnotations;

namespace api.DTOs.Job
{
    // DTOs/Job/JobUpdateDto.cs
    public class JobUpdateDto
    {
        [Required(ErrorMessage = "ID công việc không được để trống")]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(200, ErrorMessage = "Tiêu đề không quá 200 ký tự")]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Mô tả không được để trống")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Yêu cầu không được để trống")]
        public string? Requirements { get; set; }

        public string? Benefits { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Lương tối thiểu phải lớn hơn 0")]
        public decimal? SalaryFrom { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Lương tối đa phải lớn hơn 0")]
        public decimal? SalaryTo { get; set; }

        [Required(ErrorMessage = "Địa điểm không được để trống")]
        [StringLength(200, ErrorMessage = "Địa điểm không quá 200 ký tự")]
        public string? Location { get; set; }

        [Required(ErrorMessage = "Loại hình không được để trống")]
        public string? JobType { get; set; }

        [Required(ErrorMessage = "Cấp bậc không được để trống")]
        public string? ExperienceLevel { get; set; }

        [Required(ErrorMessage = "Hạn nộp không được để trống")]
        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        public bool? IsActive { get; set; }
    }
}