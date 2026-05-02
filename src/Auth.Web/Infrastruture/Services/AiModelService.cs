using Auth.Web.Core.DTOs;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace Auth.Web.Infrastruture.Services;

public class AiModelService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiOptions _geminiOptions;
    private readonly ILogger<AiModelService> _logger;
    public AiModelService(HttpClient httpClient, ILogger<AiModelService> logger,IOptions<GeminiOptions> options)
    {
        _httpClient = httpClient;
        _logger = logger;
        _geminiOptions = options.Value;
    }



    public async Task<(bool success, string massage, string result)> AskPhi2(string prompt1)
    {
        try
        {
            var prompt = $@"
                    You are a senior .NET developer.

                    Explain the topic clearly in the following format:

                    1. Definition
                    2. Simple Explanation
                    3. Example (code)
                    4. Advantages (bullet points)
                    5. Disadvantages (bullet points)

                    Use proper bullet points and clean formatting.

                    Topic: {prompt1}
                    ";
            var request = new
            {
                model = "phi3",
                prompt = prompt,
                stream = false
            };

            var json = JsonSerializer.Serialize(request);

            var response = await _httpClient.PostAsync(
                "http://localhost:11434/api/generate",
                new StringContent(json, Encoding.UTF8, "application/json")
            );

            var result = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(result);
            string res= doc.RootElement.GetProperty("response").GetString();
            return (true, "Sucess", res);
        }
        catch(Exception ex)
        {
            return (false, ex.Message, "");
        }
    }



    public async Task<(bool success, string message, string res)> GemminiAiModel(string prompt, CancellationToken  ct=default)
    {
        try
        {
            var url = $"{_geminiOptions.BaseUrl}{_geminiOptions.Model}:generateContent?key={_geminiOptions.ApiKey}";
            var query = $@"
                Return the answer in MARKDOWN format with:
                - Headings (##)
                - Bullet points
                - Code blocks (```csharp)

                Topic: {prompt}
                ";
            var requestBody = new
            {
                contents = new[]
                {
                    new {
                        parts = new[] {
                            new { text = query }
                        }
                    }
                }
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json"
            );

            // Retry (simple 2 attempts)
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                var response = await _httpClient.PostAsync(url, content, ct);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync(ct);

                    using var doc = JsonDocument.Parse(json);

                    var result = doc.RootElement
                        .GetProperty("candidates")[0]
                        .GetProperty("content")
                        .GetProperty("parts")[0]
                        .GetProperty("text")
                        .GetString();

                    return (true, "Success", result ?? "");
                }

                _logger.LogWarning("Gemini API failed (Attempt {attempt}): {status}", attempt, response.StatusCode);

                if (attempt == 2)
                {
                    return (false, $"HTTP Error: {response.StatusCode}", "");
                }

                await Task.Delay(1000, ct); // retry delay
            }

            return (false, "Unknown error", "");

        }
        catch (TaskCanceledException)
        {
            return (false, "Request timeout", "");
        }
        catch (Exception ex)
        {
            return (false, ex.Message ?? "","" );
        }
    }
}
