namespace MoveCar.Api.Models;

public class NotifyRequest
{
    public string? SessionId { get; set; }
    public string? Message { get; set; }
    public LocationInfo? Location { get; set; }
}

public class LocationInfo
{
    public double Lat { get; set; }
    public double Lng { get; set; }
}
