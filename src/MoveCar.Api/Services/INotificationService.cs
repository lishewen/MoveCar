namespace MoveCar.Api.Services;

public interface INotificationService
{
    Task SendAsync(string userKey, string carTitle, string message, string confirmUrl);
}
