using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace api.Services;

public class GemmaLocalService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GemmaLocalService> _logger;
    private readonly string _modelName;
    private readonly string _ollamaBaseUrl;

    public GemmaLocalService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<GemmaLocalService> logger)
    {
        _httpClient = httpClientFactory.CreateClient();
        _ollamaBaseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
        _modelName = configuration["Ollama:Model"] ?? "gemma2:2b";
        
        // Tăng timeout lên 5 phút cho model chạy trên CPU
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
        _httpClient.BaseAddress = new Uri(_ollamaBaseUrl);
        _logger = logger;
    }

    public async Task<string> GenerateTextAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var request = new
        {
            model = _modelName,
            prompt = prompt,
            stream = false,
            options = new
            {
                temperature = 0.2,
                num_predict = 1024,
                top_p = 0.9
            }
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            _logger.LogInformation("Gọi Gemma local: {Model} tại {Url}", _modelName, _ollamaBaseUrl);
            
            var response = await _httpClient.PostAsync("/api/generate", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(responseJson);
            var result = doc.RootElement.GetProperty("response").GetString();

            return result ?? "{}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gọi Gemma local");
            throw;
        }
    }
}