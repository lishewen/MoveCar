using Microsoft.AspNetCore.Mvc;
using MoveCar.Api.Models;
using MoveCar.Api.Services;
using System.Text.Json;

namespace MoveCar.Api.Controllers;

[ApiController]
[Route("api")]
public class ApiController : ControllerBase
{
    private readonly IRedisService _redisService;
    private readonly IUserConfigService _userConfigService;
    private readonly INotificationService _pushPlusService;
    private readonly INotificationService _barkService;
    private readonly CoordinateConvertService _coordinateConvertService;
    private readonly ILogger<ApiController> _logger;

    private static readonly TimeSpan KvTtl = TimeSpan.FromHours(1);
    private static readonly TimeSpan SessionTtl = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan RateLimitTtl = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan OwnerLocTtl = TimeSpan.FromMinutes(10);

    public ApiController(
        IRedisService redisService,
        IUserConfigService userConfigService,
        IEnumerable<INotificationService> notificationServices,
        CoordinateConvertService coordinateConvertService,
        ILogger<ApiController> logger)
    {
        _redisService = redisService;
        _userConfigService = userConfigService;
        _coordinateConvertService = coordinateConvertService;
        _logger = logger;

        var services = notificationServices.ToList();
        _pushPlusService = services.OfType<PushPlusNotificationService>().FirstOrDefault()
            ?? throw new InvalidOperationException("PushPlusNotificationService not registered");
        _barkService = services.OfType<BarkNotificationService>().FirstOrDefault()
            ?? throw new InvalidOperationException("BarkNotificationService not registered");
    }

    [HttpPost("notify")]
    public async Task<IActionResult> Notify([FromQuery] string u = "default", [FromBody] NotifyRequest? body = null)
    {
        var userKey = u.ToLowerInvariant();

        try
        {
            // Rate limiting
            var lockKey = $"movecar:lock:{userKey}";
            var isLocked = await _redisService.KeyExistsAsync(lockKey);
            if (isLocked)
            {
                return StatusCode(429, new { success = false, error = "发送频率过快，请一分钟后再试" });
            }

            var config = await _userConfigService.GetConfigAsync(userKey);
            var baseDomain = GetBaseDomain();
            var confirmUrl = $"{baseDomain}/owner-confirm?u={userKey}";
            var sessionId = body?.SessionId;
            var message = body?.Message ?? "车旁有人等待";

            var notifyText = $"🚗 挪车请求【{config.CarTitle}】\n💬 留言: {message}";

            // Store location if provided
            if (body?.Location != null && body.Location.Lat != 0)
            {
                var mapUrls = _coordinateConvertService.ConvertToMapUrls(body.Location.Lat, body.Location.Lng);
                var locData = new
                {
                    body.Location.Lat,
                    body.Location.Lng,
                    mapUrls.AmapUrl,
                    mapUrls.AppleUrl
                };
                await _redisService.SetStringAsync(
                    $"movecar:loc:{userKey}",
                    JsonSerializer.Serialize(locData),
                    KvTtl);
            }

            // Store session status
            var statusObj = new SessionStatus { Status = "waiting", SessionId = sessionId };
            await _redisService.SetStringAsync(
                $"movecar:status:{userKey}",
                JsonSerializer.Serialize(statusObj),
                SessionTtl);

            // Set rate limit lock
            await _redisService.SetStringAsync(lockKey, "1", RateLimitTtl);

            // Send notifications (fire and forget)
            _ = Task.Run(async () =>
            {
                try
                {
                    await _pushPlusService.SendAsync(userKey, config.CarTitle, notifyText, confirmUrl);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "PushPlus notification failed");
                }
            });

            _ = Task.Run(async () =>
            {
                try
                {
                    await _barkService.SendAsync(userKey, config.CarTitle, notifyText, confirmUrl);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Bark notification failed");
                }
            });

            return Ok(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Notify error for user {UserKey}", userKey);
            return StatusCode(500, new { success = false, error = "服务器内部错误" });
        }
    }

    [HttpGet("check-status")]
    public async Task<IActionResult> CheckStatus([FromQuery] string u = "default", [FromQuery] string s = "")
    {
        var userKey = u.ToLowerInvariant();
        var clientSessionId = s;

        var data = await _redisService.GetStringAsync($"movecar:status:{userKey}");
        if (string.IsNullOrEmpty(data))
        {
            return Ok(new { status = "none" });
        }

        var statusObj = JsonSerializer.Deserialize<SessionStatus>(data);
        if (statusObj == null || statusObj.SessionId != clientSessionId)
        {
            return Ok(new { status = "none" });
        }

        var ownerLocData = await _redisService.GetStringAsync($"movecar:owner_loc:{userKey}");
        object? ownerLocation = null;
        if (!string.IsNullOrEmpty(ownerLocData))
        {
            ownerLocation = JsonSerializer.Deserialize<object>(ownerLocData);
        }

        return Ok(new
        {
            status = statusObj.Status,
            ownerLocation
        });
    }

    [HttpGet("get-location")]
    public async Task<IActionResult> GetLocation([FromQuery] string u = "default")
    {
        var userKey = u.ToLowerInvariant();
        var data = await _redisService.GetStringAsync($"movecar:loc:{userKey}");
        return Content(data ?? "{}", "application/json");
    }

    [HttpPost("owner-confirm")]
    public async Task<IActionResult> OwnerConfirm([FromQuery] string u = "default", [FromBody] JsonElement? body = null)
    {
        var userKey = u.ToLowerInvariant();

        var data = await _redisService.GetStringAsync($"movecar:status:{userKey}");
        if (!string.IsNullOrEmpty(data))
        {
            var statusObj = JsonSerializer.Deserialize<SessionStatus>(data);
            if (statusObj != null)
            {
                statusObj.Status = "confirmed";

                // Check if location is provided in the body
                if (body.HasValue && body.Value.TryGetProperty("location", out var locProp))
                {
                    var lat = locProp.GetProperty("lat").GetDouble();
                    var lng = locProp.GetProperty("lng").GetDouble();
                    var mapUrls = _coordinateConvertService.ConvertToMapUrls(lat, lng);
                    var locData = new
                    {
                        lat,
                        lng,
                        amapUrl = mapUrls.AmapUrl,
                        appleUrl = mapUrls.AppleUrl
                    };
                    await _redisService.SetStringAsync(
                        $"movecar:owner_loc:{userKey}",
                        JsonSerializer.Serialize(locData),
                        OwnerLocTtl);
                }

                await _redisService.SetStringAsync(
                    $"movecar:status:{userKey}",
                    JsonSerializer.Serialize(statusObj),
                    OwnerLocTtl);
            }
        }

        return Ok(new { success = true });
    }

    [HttpGet("health")]
    public async Task<IActionResult> Health()
    {
        try
        {
            await _redisService.GetStringAsync("movecar:health:check");
            return Ok(new { status = "healthy", redis = "connected" });
        }
        catch
        {
            return StatusCode(503, new { status = "unhealthy", redis = "disconnected" });
        }
    }

    private string GetBaseDomain()
    {
        var externalUrl = Environment.GetEnvironmentVariable("EXTERNAL_URL");
        if (!string.IsNullOrEmpty(externalUrl))
        {
            return externalUrl.TrimEnd('/');
        }
        var scheme = Request.Scheme;
        var host = Request.Host.Value;
        return $"{scheme}://{host}";
    }
}
