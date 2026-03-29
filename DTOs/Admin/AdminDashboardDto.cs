// DTOs/Admin/AdminDashboardDto.cs
namespace api.DTOs.Admin
{
    public class AdminDashboardDto
    {
        public int TotalUsers { get; set; }
        public int TotalCandidates { get; set; }
        public int TotalEmployers { get; set; }
        public int TotalJobs { get; set; }
        public int ActiveJobs { get; set; }
        public int TotalApplications { get; set; }
        public decimal PendingApplications { get; set; } // tỷ lệ %
    }
}