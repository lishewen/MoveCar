using Microsoft.Extensions.Logging;

namespace MoveCar.Api.Services;

public class BarkNotificationService : INotificationService
{
    private readonly HttpClient _httpClient;
    private readonly IUserConfigService _userConfigService;
    private readonly ILogger<BarkNotificationService> _logger;

    public BarkNotificationService(
        HttpClient httpClient,
        IUserConfigService userConfigService,
        ILogger<BarkNotificationService> logger)
    {
        _httpClient = httpClient;
        _userConfigService = userConfigService;
        _logger = logger;
    }

    public async Task SendAsync(string userKey, string carTitle, string message, string confirmUrl)
    {
        var config = await _userConfigService.GetConfigAsync(userKey);
        if (string.IsNullOrEmpty(config.BarkUrl))
        {
            _logger.LogInformation("Bark URL not configured for user {UserKey}", userKey);
            return;
        }

        try
        {
            var barkUrl = config.BarkUrl.TrimEnd('/');
            var encodedTitle = Uri.EscapeDataString("挪车请求");
            var encodedMessage = Uri.EscapeDataString(message);
            var encodedConfirmUrl = Uri.EscapeDataString(confirmUrl);

            var url = $"{barkUrl}/{encodedTitle}/{encodedMessage}?url={encodedConfirmUrl}";

            var response = await _httpClient.GetAsync(url);
            var responseStr = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("Bark sent to user {UserKey}: {Status}", userKey, responseStr);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Bark error for user {UserKey}", userKey);
        }
    }
}
