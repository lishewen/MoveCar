using Microsoft.AspNetCore.Mvc;
using MoveCar.Api.Services;

namespace MoveCar.Api.Controllers;

public class PageController : Controller
{
    private readonly IUserConfigService _userConfigService;
    private readonly CoordinateConvertService _coordinateConvertService;
    private readonly ILogger<PageController> _logger;

    public PageController(
        IUserConfigService userConfigService,
        CoordinateConvertService coordinateConvertService,
        ILogger<PageController> logger)
    {
        _userConfigService = userConfigService;
        _coordinateConvertService = coordinateConvertService;
        _logger = logger;
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index([FromQuery] string u = "default")
    {
        var userKey = u.ToLowerInvariant();
        var config = await _userConfigService.GetConfigAsync(userKey);
        var baseDomain = GetBaseDomain();

        var html = HtmlTemplates.GetIndexPage(userKey, config.CarTitle, baseDomain);
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpGet("/qr")]
    public async Task<IActionResult> Qr([FromQuery] string u = "default")
    {
        var userKey = u.ToLowerInvariant();
        var config = await _userConfigService.GetConfigAsync(userKey);
        var baseDomain = GetBaseDomain();
        var targetUrl = $"{baseDomain}/?u={userKey}";

        var html = HtmlTemplates.GetQrPage(userKey, config.CarTitle, targetUrl);
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpGet("/owner-confirm")]
    public async Task<IActionResult> OwnerConfirm([FromQuery] string u = "default")
    {
        var userKey = u.ToLowerInvariant();
        var config = await _userConfigService.GetConfigAsync(userKey);
        var baseDomain = GetBaseDomain();

        var html = HtmlTemplates.GetOwnerConfirmPage(userKey, config.CarTitle, baseDomain);
        return Content(html, "text/html; charset=utf-8");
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
