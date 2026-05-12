using MoveCar.Api.Models;

namespace MoveCar.Api.Services;

public interface IUserConfigService
{
    Task<UserConfig> GetConfigAsync(string userKey);
}
