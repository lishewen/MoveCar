namespace MoveCar.Api.Models;

public class UserConfig
{
    public string CarTitle { get; set; } = "车主";
    public string? PushPlusToken { get; set; }
    public string? BarkUrl { get; set; }
    public string? PhoneNumber { get; set; }
}
