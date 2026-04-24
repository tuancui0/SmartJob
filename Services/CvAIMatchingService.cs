using System.Text;
using System.Text.Json;
using api.Data;
using api.DTOs.CV;
using api.Models;
using Microsoft.EntityFrameworkCore;

namespace api.Services;

public class CvAIMatchingService
{
    private readonly ApplicationDBContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<CvAIMatchingService> _logger;
    private readonly string _geminiApiKey;
    private readonly string _geminiEndpoint = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent";
    private readonly GemmaLocalService _gemmaLocal;

    public CvAIMatchingService(
        ApplicationDBContext context,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<CvAIMatchingService> logger,
        GemmaLocalService gemmaLocal)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _geminiApiKey = configuration["Google:GeminiApiKey"] ?? "";
        _gemmaLocal = gemmaLocal;
    }

    // ==================== TEST METHOD ====================

    public async Task<string> TestAiAsync(string cvContent, string jobDescription)
    {
        var prompt = $@"
Phân tích nhanh CV và job sau. Trả về JSON ngắn gọn, KHÔNG xuống dòng thừa:

CV: {cvContent}

MÔ TẢ CÔNG VIỆC: {jobDescription}

Format: {{""matchScore"":0-100,""matchingSkills"":[""a""],""missingSkills"":[""b""],""feedback"":""c""}}";

        return await CallAIAsync(prompt);
    }

    // ==================== MATCH METHODS ====================

    public async Task<CvMatchResponse> MatchCvWithJobAsync(int cvId, int jobId, int candidateProfileId)
    {
        var result = new CvMatchResponse
        {
            CvId = cvId,
            JobId = jobId,
            AnalyzedAt = DateTime.UtcNow
        };

        try
        {
            var cv = await _context.CVs
                .FirstOrDefaultAsync(c => c.Id == cvId && c.CandidateProfileId == candidateProfileId);

            if (cv == null)
            {
                result.AiFeedback = "Không tìm thấy CV";
                return result;
            }

            result.CvName = cv.FileName;
            var cvContent = await ExtractCvContentAsync(cv);

            if (string.IsNullOrEmpty(cvContent))
            {
                result.AiFeedback = "Không thể đọc nội dung CV";
                return result;
            }

            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null)
            {
                result.AiFeedback = "Không tìm thấy công việc";
                return result;
            }

            result.JobTitle = job.Title;

            var prompt = $@"
Bạn là chuyên gia tuyển dụng IT. Hãy phân tích CV và mô tả công việc sau:

CV:
{cvContent}

MÔ TẢ CÔNG VIỆC:
Tiêu đề: {job.Title}
Mô tả: {job.Description ?? ""}
Yêu cầu: {job.Requirements ?? ""}

Hãy trả về JSON duy nhất, không có text nào khác ngoài JSON, với format:
{{
    ""matchScore"": 0-100,
    ""matchingSkills"": [""kỹ năng phù hợp tìm thấy trong CV""],
    ""missingSkills"": [""kỹ năng quan trọng còn thiếu""],
    ""feedback"": ""đánh giá ngắn gọn 1-2 câu""
}}";

            var aiResponse = await CallAIAsync(prompt);
            result = ParseMatchResponse(aiResponse, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error matching CV {CvId} with Job {JobId}", cvId, jobId);
            result.AiFeedback = $"Lỗi: {ex.Message}";
        }

        return result;
    }

    public async Task<List<CvMatchResponse>> BatchMatchCvsWithJobAsync(int jobId, List<int>? cvIds, int candidateProfileId)
    {
        var results = new List<CvMatchResponse>();

        var cvsToMatch = cvIds != null && cvIds.Any()
            ? await _context.CVs.Where(c => cvIds.Contains(c.Id) && c.CandidateProfileId == candidateProfileId).ToListAsync()
            : await _context.CVs.Where(c => c.CandidateProfileId == candidateProfileId).ToListAsync();

        foreach (var cv in cvsToMatch)
        {
            var matchResult = await MatchCvWithJobAsync(cv.Id, jobId, candidateProfileId);
            results.Add(matchResult);
            await Task.Delay(1000);
        }

        return results.OrderByDescending(r => r.MatchScore).ToList();
    }

    // ==================== SCAN & MATCH WITH ALL JOBS ====================

    public async Task<List<CvMatchResponse>> ScanAndMatchWithAllJobsAsync(int cvId, int candidateProfileId, int topK = 5)
    {
        var results = new List<CvMatchResponse>();

        try
        {
            var cv = await _context.CVs
                .FirstOrDefaultAsync(c => c.Id == cvId && c.CandidateProfileId == candidateProfileId);

            if (cv == null) return results;

            var cvContent = await ExtractCvContentAsync(cv);
            if (string.IsNullOrEmpty(cvContent)) return results;

            var jobs = await _context.Jobs
                .Where(j => j.IsActive == true)
                .Select(j => new { j.Id, j.Title, j.Requirements, j.Description })
                .ToListAsync();

            if (!jobs.Any()) return results;

            _logger.LogInformation("Bắt đầu quét CV {CvId} với {JobCount} công việc từ DB", cvId, jobs.Count);

            var truncatedCv = cvContent.Length > 1500 ? cvContent.Substring(0, 1500) : cvContent;
            var jobsSummary = string.Join("\n", jobs.Select((j, idx) => $"{idx + 1}. [{j.Id}] {j.Title}"));

            var quickPrompt = $@"
Dựa vào CV sau, chọn ra {topK * 2} công việc có khả năng phù hợp nhất:

CV: {truncatedCv}

DANH SÁCH CÔNG VIỆC:
{jobsSummary}

Trả về JSON: {{""topJobIds"": [id1, id2, ...]}}";

            var quickResponse = await CallAIAsync(quickPrompt);
            var topJobIds = ExtractJobIdsFromResponse(quickResponse, jobs.Select(j => j.Id).ToList());

            var filteredJobs = jobs.Where(j => topJobIds.Contains(j.Id)).ToList();

            foreach (var job in filteredJobs)
            {
                var matchResult = await MatchCvWithJobAsync(cvId, job.Id, candidateProfileId);
                matchResult.JobTitle = job.Title;
                results.Add(matchResult);
                await Task.Delay(500);
            }

            return results.OrderByDescending(r => r.MatchScore).Take(topK).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi quét CV {CvId}", cvId);
            return results;
        }
    }

    // ==================== HELPER METHODS ====================

    private async Task<string> ExtractCvContentAsync(CV cv)
    {
        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", cv.FileUrl.TrimStart('/'));

        if (!System.IO.File.Exists(filePath))
            return string.Empty;

        if (cv.FileName.EndsWith(".html"))
        {
            var html = await System.IO.File.ReadAllTextAsync(filePath);
            var plainText = System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", " ");
            plainText = System.Text.RegularExpressions.Regex.Replace(plainText, @"\s+", " ");
            return plainText.Trim();
        }
        else if (cv.FileName.EndsWith(".pdf"))
        {
            return "[Nội dung PDF - Tính năng đang phát triển]";
        }
        else if (cv.FileName.EndsWith(".docx") || cv.FileName.EndsWith(".doc"))
        {
            return "[Nội dung Word - Tính năng đang phát triển]";
        }

        return await System.IO.File.ReadAllTextAsync(filePath);
    }

    private CvMatchResponse ParseMatchResponse(string aiResponse, CvMatchResponse result)
    {
        try
        {
            var json = aiResponse.Replace("```json", "").Replace("```", "").Trim();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            result.MatchScore = root.TryGetProperty("matchScore", out var score) ? score.GetDouble() : 0;
            result.MatchLevel = result.MatchScore >= 70 ? "Cao" : (result.MatchScore >= 40 ? "Trung bình" : "Thấp");
            result.AiFeedback = root.TryGetProperty("feedback", out var fb) ? fb.GetString() ?? "" : "";

            if (root.TryGetProperty("matchingSkills", out var matchSkills))
            {
                result.MatchingSkills = matchSkills.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
            }

            if (root.TryGetProperty("missingSkills", out var missSkills))
            {
                result.MissingSkills = missSkills.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
            }
        }
        catch (JsonException)
        {
            result.MatchScore = 50;
            result.MatchLevel = "Trung bình";
            result.AiFeedback = "Đã phân tích nhưng không thể trích xuất điểm số chi tiết";
        }

        return result;
    }

    private List<int> ExtractJobIdsFromResponse(string response, List<int> defaultIds)
    {
        try
        {
            var json = response.Replace("```json", "").Replace("```", "").Trim();
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("topJobIds", out var idsElement))
            {
                return idsElement.EnumerateArray().Select(x => x.GetInt32()).ToList();
            }
        }
        catch { }

        return defaultIds.Take(10).ToList();
    }

    private async Task<string> CallAIAsync(string prompt, int retryCount = 0)
    {
        try
        {
            _logger.LogInformation("Gọi Gemma local cho prompt: {PromptLength} ký tự", prompt.Length);
            var result = await _gemmaLocal.GenerateTextAsync(prompt);

            if (!string.IsNullOrEmpty(result) && !result.Contains("error", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation("Gemma local response thành công");
                return result;
            }

            _logger.LogWarning("Gemma local trả về kết quả không hợp lệ, fallback sang Gemini");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gemma local gặp lỗi, fallback sang Gemini");
        }

        if (string.IsNullOrEmpty(_geminiApiKey))
        {
            _logger.LogError("Không có Gemini API key và Gemma local không hoạt động");
            return $"{{\"matchScore\":50,\"feedback\":\"Hệ thống AI tạm thời không khả dụng\"}}";
        }

        return await CallGeminiAsync(prompt, retryCount);
    }

    private async Task<string> CallGeminiAsync(string prompt, int retryCount = 0)
    {
        var client = _httpClientFactory.CreateClient();

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                maxOutputTokens = 800
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var response = await client.PostAsync($"{_geminiEndpoint}?key={_geminiApiKey}", new StringContent(json, Encoding.UTF8, "application/json"));
        var responseContent = await response.Content.ReadAsStringAsync();

        if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests && retryCount < 3)
        {
            var delay = TimeSpan.FromSeconds(Math.Pow(2, retryCount));
            _logger.LogWarning("Gemini API rate limit, retry {RetryCount}/3", retryCount + 1);
            await Task.Delay(delay);
            return await CallGeminiAsync(prompt, retryCount + 1);
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error: {Response}", responseContent);
            return $"{{\"matchScore\":50,\"feedback\":\"API Error\"}}";
        }

        try
        {
            using var doc = JsonDocument.Parse(responseContent);
            var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
            return text ?? "{}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Gemini response");
            return "{}";
        }
    }
}