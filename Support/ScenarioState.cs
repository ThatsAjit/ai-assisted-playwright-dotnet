using HotelTests.Pages;
using Microsoft.Playwright;
using Reqnroll;

namespace HotelTests.Support;

/// <summary>
/// State shared between step classes within one scenario. Reqnroll's context injection creates
/// a fresh instance per scenario and passes it to every binding class that takes it in its constructor.
/// </summary>
public class ScenarioState
{
    public IPage Page { get; set; } = null!;
    public HomePage? Home { get; set; }
    public BookingPage? Booking { get; set; }
    public AdminPage? Admin { get; set; }
    public DateOnly? Checkin { get; set; }
    public DateOnly? Checkout { get; set; }
    public string? NewRoomNumber { get; set; }

    /// <summary>Messages from every JS alert raised during the scenario, most recent last.</summary>
    public List<string> Alerts { get; } = new();
    public string? HealReportPath { get; set; }

    public HomePage RequireHome() => Home ?? throw new InvalidOperationException("The hotel site has not been opened in this scenario.");
    public BookingPage RequireBooking() => Booking ?? throw new InvalidOperationException("No booking page is open.");
    public AdminPage RequireAdmin() => Admin ?? throw new InvalidOperationException("The admin area is not open.");
    public DateOnly RequireCheckin() => Checkin ?? throw new InvalidOperationException("No stay dates have been chosen.");
    public string RequireNewRoomNumber() => NewRoomNumber ?? throw new InvalidOperationException("No room has been created in this scenario.");

    /// <summary>Single-column table: Reqnroll treats the first row as a header, so include it.</summary>
    public static List<string> Column(DataTable table)
    {
        var list = new List<string> { table.Header.First() };
        list.AddRange(table.Rows.Select(r => r[0]));
        return list;
    }

    /// <summary>Two-column key/value table: Reqnroll treats the first row as a header, so include it.</summary>
    public static Dictionary<string, string> KeyValues(DataTable table)
    {
        var map = table.Rows.ToDictionary(r => r[0], r => r[1]);
        map[table.Header.ElementAt(0)] = table.Header.ElementAt(1);
        return map;
    }
}
