using MoveCar.Api.Models;

namespace MoveCar.Api.Services;

public class UserConfigService : IUserConfigService
{
    private readonly IConfiguration _configuration;

    public UserConfigService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<UserConfig> GetConfigAsync(string userKey)
    {
        var config = new UserConfig
        {
            CarTitle = GetUserConfig(userKey, "CAR_TITLE") ?? "车主",
            PushPlusToken = GetUserConfig(userKey, "PUSHPLUS_TOKEN"),
            BarkUrl = GetUserConfig(userKey, "BARK_URL"),
            PhoneNumber = GetUserConfig(userKey, "PHONE_NUMBER")
        };

        return Task.FromResult(config);
    }

    private string? GetUserConfig(string userKey, string envPrefix)
    {
        var specificKey = $"{envPrefix}_{userKey.ToUpperInvariant()}";
        var value = Environment.GetEnvironmentVariable(specificKey)
                     ?? Environment.GetEnvironmentVariable(envPrefix);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
