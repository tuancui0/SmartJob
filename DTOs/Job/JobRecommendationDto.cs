namespace api.DTOs.Job
{
    public class JobRecommendationDto : JobListDto
    {
        public double MatchScore { get; set; } // 0-100 (từ AI matching)
        public List<string> MatchedSkills { get; set; } = new List<string>();
        public List<string> MissingSkills { get; set; } = new List<string>();
    }
}   