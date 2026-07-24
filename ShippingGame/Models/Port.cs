namespace ShippingGame.Models;

/// <summary>
/// Represents World's Harbour
/// Latitude and Longitude with degrees
/// </summary>
public record Port(
    string Id,
    string Name,
    string Country,
    double Latitude,
    double Longitude
);

