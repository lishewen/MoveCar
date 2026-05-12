using MoveCar.Api.Models;

namespace MoveCar.Api.Services;

public class CoordinateConvertService
{
    private const double A = 6378245.0;
    private const double Ee = 0.00669342162296594323;

    public UserLocation ConvertToMapUrls(double lat, double lng)
    {
        var gcj = Wgs84ToGcj02(lat, lng);
        return new UserLocation
        {
            Lat = gcj.lat,
            Lng = gcj.lng,
            AmapUrl = $"https://uri.amap.com/marker?position={gcj.lng},{gcj.lat}&name=扫码者位置",
            AppleUrl = $"https://maps.apple.com/?ll={gcj.lat},{gcj.lng}&q=扫码者位置"
        };
    }

    private (double lat, double lng) Wgs84ToGcj02(double lat, double lng)
    {
        if (lng < 72.004 || lng > 137.8347 || lat < 0.8293 || lat > 55.8271)
            return (lat, lng);

        var dLat = TransformLat(lng - 105.0, lat - 35.0);
        var dLng = TransformLng(lng - 105.0, lat - 35.0);

        var radLat = lat / 180.0 * Math.PI;
        var magic = Math.Sin(radLat);
        var sqrtMagic = Math.Sqrt(1 - Ee * magic * magic);

        dLat = (dLat * 180.0) / ((A * (1 - Ee)) / (magic * sqrtMagic) * Math.PI);
        dLng = (dLng * 180.0) / (A / sqrtMagic * Math.Cos(radLat) * Math.PI);

        return (lat + dLat, lng + dLng);
    }

    private double TransformLat(double x, double y)
    {
        var ret = -100.0 + 2.0 * x + 3.0 * y + 0.2 * y * y
                  + 0.1 * x * y + 0.2 * Math.Sqrt(Math.Abs(x));
        ret += (20.0 * Math.Sin(6.0 * x * Math.PI)
                + 20.0 * Math.Sin(2.0 * x * Math.PI)) * 2.0 / 3.0;
        ret += (20.0 * Math.Sin(y * Math.PI)
                + 40.0 * Math.Sin(y / 3.0 * Math.PI)) * 2.0 / 3.0;
        ret += (160.0 * Math.Sin(y / 12.0 * Math.PI)
                + 320.0 * Math.Sin(y * Math.PI / 30.0)) * 2.0 / 3.0;
        return ret;
    }

    private double TransformLng(double x, double y)
    {
        var ret = 300.0 + x + 2.0 * y + 0.1 * x * x
                  + 0.1 * x * y + 0.1 * Math.Sqrt(Math.Abs(x));
        ret += (20.0 * Math.Sin(6.0 * x * Math.PI)
                + 20.0 * Math.Sin(2.0 * x * Math.PI)) * 2.0 / 3.0;
        ret += (20.0 * Math.Sin(x * Math.PI)
                + 40.0 * Math.Sin(x / 3.0 * Math.PI)) * 2.0 / 3.0;
        ret += (150.0 * Math.Sin(x / 12.0 * Math.PI)
                + 300.0 * Math.Sin(x / 30.0 * Math.PI)) * 2.0 / 3.0;
        return ret;
    }
}
