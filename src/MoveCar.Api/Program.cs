using MoveCar.Api.Middleware;
using MoveCar.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Aspire ServiceDefaults (OpenTelemetry, resilience, service discovery)
builder.AddServiceDefaults();

// Aspire Redis integration (connection string from AppHost orchestration)
builder.AddRedisClient("redis");

// Services
builder.Services.AddSingleton<IRedisService, RedisService>();
builder.Services.AddSingleton<IUserConfigService, UserConfigService>();
builder.Services.AddSingleton<CoordinateConvertService>();

// Notification services
builder.Services.AddHttpClient<PushPlusNotificationService>();
builder.Services.AddHttpClient<BarkNotificationService>();
builder.Services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<PushPlusNotificationService>());
builder.Services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<BarkNotificationService>());

// Controllers
builder.Services.AddControllers();

var app = builder.Build();

// Aspire default endpoints (/health in development)
app.MapDefaultEndpoints();

// Middleware
app.UseMiddleware<ExceptionHandlerMiddleware>();

// Routing
app.UseRouting();

app.MapControllers();

var port = Environment.GetEnvironmentVariable("PORT");
var listenPort = !string.IsNullOrEmpty(port) ? int.Parse(port) : 3000;

app.Logger.LogInformation("MoveCar API starting on port {Port}", listenPort);
app.Run($"http://0.0.0.0:{listenPort}");
