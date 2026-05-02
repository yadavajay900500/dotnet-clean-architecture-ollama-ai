namespace Auth.Web.Core.DTOs;

public record ErrorResponse(string Error, int StatusCode);
public record MessageResponse(string Message);

public class AiRequest
{
    public string Prompt { get; set; } = string.Empty;
}

public class GeminiOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gemini-2.5-flash";
    public string BaseUrl { get; set; } = string.Empty;
}
