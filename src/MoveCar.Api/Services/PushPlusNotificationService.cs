using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace MoveCar.Api.Services;

public class PushPlusNotificationService : INotificationService
{
    private readonly HttpClient _httpClient;
    private readonly IUserConfigService _userConfigService;
    private readonly ILogger<PushPlusNotificationService> _logger;

    public PushPlusNotificationService(
        HttpClient httpClient,
        IUserConfigService userConfigService,
        ILogger<PushPlusNotificationService> logger)
    {
        _httpClient = httpClient;
        _userConfigService = userConfigService;
        _logger = logger;
    }

    public async Task SendAsync(string userKey, string carTitle, string message, string confirmUrl)
    {
        var config = await _userConfigService.GetConfigAsync(userKey);
        if (string.IsNullOrEmpty(config.PushPlusToken))
        {
            _logger.LogInformation("PushPlus token not configured for user {UserKey}", userKey);
            return;
        }

        try
        {
            var content = new
            {
                token = config.PushPlusToken,
                title = $"🚗 挪车请求：{carTitle}",
                content = message.Replace("\n", "<br>") + $"<br><br><a href=\"{confirmUrl}\">【点击处理】</a>",
                template = "html"
            };

            var json = JsonSerializer.Serialize(content);
            var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("http://www.pushplus.plus/send", httpContent);
            var responseStr = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("PushPlus sent to user {UserKey}: {Status}", userKey, responseStr);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PushPlus error for user {UserKey}", userKey);
        }
    }
}
