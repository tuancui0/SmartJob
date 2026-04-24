public class CvMatchResponse
    {
        public int CvId { get; set; }
        public string CvName { get; set; } = string.Empty;
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public double MatchScore { get; set; }
        public string MatchLevel { get; set; } = string.Empty;
        public List<string> MatchingSkills { get; set; } = new();
        public List<string> MissingSkills { get; set; } = new();
        public string AiFeedback { get; set; } = string.Empty;
        public DateTime AnalyzedAt { get; set; }
    }