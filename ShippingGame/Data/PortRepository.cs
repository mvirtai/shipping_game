using System;
using System.Collections.Generic;
using System.Linq;
using ShippingGame.Models;

namespace ShippingGame.Data;

public static class PortRepository
{
    private static readonly List<Port> PortsList = new()
    {
        new Port("ROT", "Rotterdam", "Hollanti", 51.95, 4.14),
        new Port("HAM", "Hampuri", "Saksa", 53.55, 9.99),
        new Port("HEL", "Helsinki", "Suomi", 60.16, 24.94),
        new Port("NYC", "New York", "Yhdysvallat", 40.71, -74.00),
        new Port("SIN", "Singapore", "Singapore", 1.35, 103.82),
        new Port("SHA", "Shanghai", "Kiina", 31.23, 121.47),
        new Port("SUE", "Suez", "Egypti", 29.97, 32.55)
    };

    public static IReadOnlyList<Port> GetAllPorts() => PortsList.AsReadOnly();

    public static Port? GetById(string id) =>
        PortsList.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}