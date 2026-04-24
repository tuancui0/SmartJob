namespace api.DTOs.CV;

public class CvMatchRequest
{
    public int CvId { get; set; }
    public int JobId { get; set; }
    public string? JobDescription { get; set; } // Nếu không có sẵn trong DB
}

public class CvMatchResponse
{
    public int CvId { get; set; }
    public string CvName { get; set; } = string.Empty;
    public int JobId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public double MatchScore { get; set; } // 0-100
    public string MatchLevel { get; set; } = string.Empty; // "Cao", "Trung bình", "Thấp"
    public List<string> MatchingSkills { get; set; } = new();
    public List<string> MissingSkills { get; set; } = new();
    public string AiFeedback { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; }
}

public class BatchMatchRequest
{
    public int JobId { get; set; }
    public List<int> CvIds { get; set; } = new(); // Nếu để trống thì lấy tất cả CV của user
}