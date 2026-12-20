// =====================================================
// FILE: ProjectClockController.cs
// PURPOSE: Backend ki simulated ya normal clock reading ko screens aur date queries ke liye synchronize karo.
// SCREEN / FEATURE: Project clock
// PARENT / CALLER: Program.cs aur ASP.NET route dispatch
// RELATED FRONTEND: ProjectClockControl.jsx, useProjectClock.js, projectClock.js
// BACKEND CONTROLLER: ProjectClockController.cs
// BACKEND REPOSITORY: —
// DATABASE TABLES: —
// API ENDPOINTS: GET /api/project-clock, PUT /project-clock/settings
// FUNCTIONALITIES: GetClock, SetClock, IsLocalHost, ReadClock, ClockInput
// COMMON CHANGES: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
// OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
// =====================================================

using fyp2.Models;
using System.Globalization;
using System.Net;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProjectClockController(ProjectClock clock) : ControllerBase
{
    // =====================================================
    // START TASK: PROJECT CLOCK / GET CLOCK
    // SEARCH ID: PROJECT_CLOCK
    // =====================================================
    // PURPOSE: Backend ki simulated ya normal clock reading ko screens aur date queries ke liye synchronize karo.
    // DATA SOURCE: GET /api/project-clock → (). ASP.NET route/query ya complex model ki inferred binding use karta hai.
    // WORKING: Current project clock reading ReadClock se le kar Ok response mein frontend ko do.
    // RELATED FILES: ProjectClockController.cs → ReadClock, ProjectClock.cs → Read, ProjectClockControl.jsx → ProjectClockControl, useProjectClock.js → ProjectClockSync, useProjectClock.js → useEffect, useProjectClock.js → useProjectClockReady.
    // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
    // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
    // =====================================================
    [HttpGet("/api/project-clock")]
    public IActionResult GetClock() => Ok(ReadClock());
    // =====================================================
    // END TASK: PROJECT CLOCK / GET CLOCK
    // SEARCH ID: PROJECT_CLOCK
    // =====================================================

    // Both local frontends can update the shared clock.
    // =====================================================
    // START TASK: PROJECT CLOCK / SET CLOCK
    // SEARCH ID: PROJECT_CLOCK
    // =====================================================
    // PURPOSE: Backend ki simulated ya normal clock reading ko screens aur date queries ke liye synchronize karo.
    // DATA SOURCE: PUT /project-clock/settings → (ClockInput input). ASP.NET route/query ya complex model ki inferred binding use karta hai.
    // WORKING: Received clock configuration ko project-clock settings flow mein apply karo aur latest clock reading response mein do.
    // RELATED FILES: ProjectClockController.cs → IsLocalHost, ProjectClockController.cs → ReadClock, ProjectClock.cs → Read, ProjectClockControl.jsx → ProjectClockControl, useProjectClock.js → ProjectClockSync, useProjectClock.js → useEffect.
    // MODIFICATION GUIDE: Input change ke liye frontend params/data, controller binding aur repository signature/SQL parameter ek sath dekho. Response field ka naam badle to mapper bhi check karo.
    // REUSE GUIDE: Isi service/controller pattern mein params/body, result aur error branches match karke naya task joro.
    // =====================================================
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

        clock.Set(localTime);
        return Ok(ReadClock());
    }
    // =====================================================
    // END TASK: PROJECT CLOCK / SET CLOCK
    // SEARCH ID: PROJECT_CLOCK
    // =====================================================

    // =====================================================
    // START TASK: IS LOCAL HOST
    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_IS_LOCAL_HOST
    // =====================================================
    // PURPOSE: Is Local Host ka backend qadam chalana.
    // DATA SOURCE: Caller arguments (string host) deta hai.
    // WORKING: Return type bool.
    // RELATED FILES: —.
    // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
    // =====================================================
    private static bool IsLocalHost(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
    // =====================================================
    // END TASK: IS LOCAL HOST
    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_IS_LOCAL_HOST
    // =====================================================

    // =====================================================
    // START TASK: READ CLOCK
    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_READ_CLOCK
    // =====================================================
    // PURPOSE: Read Clock ka backend qadam chalana.
    // DATA SOURCE: Is method ka explicit parameter nahin.
    // WORKING: Return type object.
    // RELATED FILES: —.
    // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
    // =====================================================
    private object ReadClock()
    {
        var reading = clock.Read();
        return new { localTime = reading.LocalTime, timeZone = ProjectClock.TimeZone, revision = reading.Revision };
    }
    // =====================================================
    // END TASK: READ CLOCK
    // SEARCH ID: BACKEND_PROJECT_CLOCK_CONTROLLER_PROJECT_CLOCK_CONTROLLER_READ_CLOCK
    // =====================================================

}
