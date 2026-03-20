namespace api.DTOs.Job
{
    public class JobApplicationDetailDto : JobApplicationDto
    {
        public string? CandidateName { get; set; }
        public string? CandidateEmail { get; set; }     // nếu cho phép hiển thị
        public string? CoverLetter { get; set; }
        public string? CVFileUrl { get; set; }          // link tải CV
        public string? CVFileName { get; set; }
        // Có thể thêm: public string NoteFromEmployer { get; set; }
    }
}