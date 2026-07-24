using ShippingGame.Models;

namespace ShippingGame.Services;

public static class DistanceCalculator
{
    // Maapallon keskisäde merimaileina (Nautical Miles)
    private const double EarthRadiusNauticalMiles = 3440.065;

    /// <summary>
    /// Laskee etäisyyden kahden sataman välillä merimaileina (NM).
    /// </summary>
    public static double CalculateDistanceNm(Port origin, Port destination)
    {
        return CalculateDistanceNm(
            origin.Latitude, origin.Longitude,
            destination.Latitude, destination.Longitude
        );
    }

    /// <summary>
    /// Laskee etäisyyden kahden koordinaatin välillä merimaileina (NM).
    /// </summary>
    public static double CalculateDistanceNm(double lat1, double lon1, double lat2, double lon2)
    {
        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);

        double rLat1 = ToRadians(lat1);
        double rLat2 = ToRadians(lat2);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + 
                   Math.Cos(rLat1) * Math.Cos(rLat2) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return EarthRadiusNauticalMiles * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * (Math.PI / 180.0);
    }
}