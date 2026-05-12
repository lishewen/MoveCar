using System.Text.Json.Serialization;

namespace MoveCar.Api.Models;

public class SessionStatus
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("sessionId")]
    public string? SessionId { get; set; }
}
