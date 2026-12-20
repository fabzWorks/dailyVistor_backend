using fyp2.Models;
using System.Globalization;
using System.Net;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProjectClockController : ControllerBase
{
    private readonly ProjectClock _clock;

    // Project clock set karta hai.
    public ProjectClockController(ProjectClock clock)
    {
        _clock = clock;
    }

    // SEARCH ID: PROJECT_CLOCK
    // Current project date/time aur clock mode deta hai.
    // Frontend: Project Clock Sync.
    // Base URL: http://127.0.0.1:5298
    // Endpoint: GET /api/project-clock
    [HttpGet("/api/project-clock")]
    public IActionResult GetClock()
    {
        return Ok(ReadClock());
    }
    // SEARCH ID: PROJECT_CLOCK

    // Both local frontends can update the shared clock.
    // SEARCH ID: PROJECT_CLOCK
    // Local settings se simulated time set ya normal clock restore karta hai.
    // Frontend: Project Clock Control.
    // Base URL: http://127.0.0.1:5298
    // Endpoint: PUT /project-clock/settings
    [HttpPut("/project-clock/settings")]
    public IActionResult SetClock(ClockInput input)
    {
        var address = HttpContext.Connection.RemoteIpAddress;
        if (address is null || !IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address)
            || !IsLocalHost(Request.Host.Host)
            || !Uri.TryCreate(Request.Headers.Origin, UriKind.Absolute, out var origin)
            || origin.Scheme is not ("http" or "https") || !IsLocalHost(origin.Host))
        {
            return StatusCode(403, new { message = "Open Project Clock on the backend computer using localhost to change the time." });
        }

        DateTime? localTime = null;
        if (input.LocalTime is not null)
        {
            if (!DateTime.TryParseExact(input.LocalTime, ["yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss"], CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed)
                || parsed.Year is < 1971 or > 2037)
            {
                return BadRequest(new { message = "Choose a date from 1971 to 2037 and a valid time." });
            }

            localTime = parsed;
        }

        _clock.Set(localTime);
        return Ok(ReadClock());
    }
    // SEARCH ID: PROJECT_CLOCK

    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_IS_LOCAL_HOST
    // Check karta hai ke host local computer hai.
    // Endpoint: Backend helper.
    private static bool IsLocalHost(string host)
    {
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
    }
    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_IS_LOCAL_HOST

    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_READ_CLOCK
    // Project clock ka time, time zone aur revision parhta hai.
    // Endpoint: Backend helper.
    private object ReadClock()
    {
        var reading = _clock.Read();
        return new { localTime = reading.LocalTime, timeZone = ProjectClock.TimeZone, revision = reading.Revision };
    }
    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_READ_CLOCK

}
