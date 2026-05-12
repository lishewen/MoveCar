using System.Text.Json.Serialization;

namespace MoveCar.Api.Models;

public class UserLocation
{
    [JsonPropertyName("lat")]
    public double Lat { get; set; }

    [JsonPropertyName("lng")]
    public double Lng { get; set; }

    [JsonPropertyName("amapUrl")]
    public string? AmapUrl { get; set; }

    [JsonPropertyName("appleUrl")]
    public string? AppleUrl { get; set; }
}
