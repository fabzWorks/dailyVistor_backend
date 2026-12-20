// =====================================================
// FILE: ProjectClock.cs
// PURPOSE: Backend ki simulated ya normal clock reading ko screens aur date queries ke liye synchronize karo.
// SCREEN / FEATURE: Project clock
// PARENT / CALLER: —
// RELATED FRONTEND: ProjectClockControl.jsx, useProjectClock.js, projectClock.js
// BACKEND CONTROLLER: ProjectClockController.cs
// BACKEND REPOSITORY: —
// DATABASE TABLES: —
// API ENDPOINTS: GET /api/project-clock, PUT /project-clock/settings
// FUNCTIONALITIES: ProjectClock, Read, Set, ClockSetting, ClockReading
// COMMON CHANGES: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
// =====================================================

using System.Text.Json;

namespace fyp2.Data;

public sealed class ProjectClock
{
    public const string TimeZone = "Asia/Karachi";
    public const string SqlTimeZone = "+05:00";
    public static readonly TimeSpan LocalOffset = TimeSpan.FromHours(5);

    private readonly TimeProvider _systemTime;
    private readonly string _statePath;
    private readonly object _gate = new();
    private DateTimeOffset _anchorTime;
    private long _anchorTimestamp;
    private Guid? _revision;

    // =====================================================
    // START TASK: PROJECT CLOCK
    // SEARCH ID: BACKEND_PROJECT_CLOCK_PROJECT_CLOCK_PROJECT_CLOCK
    // =====================================================
    // PURPOSE: Project Clock ka application qadam chalana.
    // DATA SOURCE: Program.cs ki dependency injection yahan (TimeProvider systemTime, IWebHostEnvironment environment, IConfiguration configuration) deti hai. Instance field mein reference store hota hai.
    // WORKING: Injected dependency ko field mein rakho taake request ke methods wahi connection factory, repository ya clock use kar saken.
    // RELATED FILES: —.
    // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
    // =====================================================
    public ProjectClock(TimeProvider systemTime, IWebHostEnvironment environment, IConfiguration configuration)
    {
        _systemTime = systemTime;
        _statePath = configuration["ProjectClock:StatePath"]
            ?? Path.Combine(environment.ContentRootPath, "App_Data", "project-clock.json");
        var setting = File.Exists(_statePath)
            ? JsonSerializer.Deserialize<ClockSetting>(File.ReadAllText(_statePath))
            : null;
        _anchorTimestamp = _systemTime.GetTimestamp();
        _anchorTime = _systemTime.GetUtcNow() + (setting?.Offset ?? TimeSpan.Zero);
        _revision = setting?.Revision;
    }
    // =====================================================
    // END TASK: PROJECT CLOCK
    // SEARCH ID: BACKEND_PROJECT_CLOCK_PROJECT_CLOCK_PROJECT_CLOCK
    // =====================================================

    // =====================================================
    // START TASK: PROJECT CLOCK / READ
    // SEARCH ID: PROJECT_CLOCK
    // =====================================================
    // PURPOSE: Backend ki simulated ya normal clock reading ko screens aur date queries ke liye synchronize karo.
    // DATA SOURCE: Is method ka explicit parameter nahin.
    // WORKING: Return type ClockReading.
    // RELATED FILES: ProjectClockController.cs → GetClock, ProjectClockController.cs → SetClock, ProjectClockControl.jsx → ProjectClockControl, useProjectClock.js → ProjectClockSync, useProjectClock.js → useEffect, useProjectClock.js → useProjectClockReady.
    // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
    // =====================================================
    public ClockReading Read()
    {
        lock (_gate)
        {
            var projectTime = _anchorTime + _systemTime.GetElapsedTime(_anchorTimestamp);
            return new ClockReading(projectTime.ToOffset(LocalOffset), _revision);
        }
    }
    // =====================================================
    // END TASK: PROJECT CLOCK / READ
    // SEARCH ID: PROJECT_CLOCK
    // =====================================================

    // =====================================================
    // START TASK: SET
    // SEARCH ID: BACKEND_PROJECT_CLOCK_PROJECT_CLOCK_SET
    // =====================================================
    // PURPOSE: Set ka backend qadam chalana.
    // DATA SOURCE: Caller arguments (DateTime? localTime) deta hai.
    // WORKING: Return type void.
    // RELATED FILES: —.
    // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
    // =====================================================
    public void Set(DateTime? localTime)
    {
        lock (_gate)
        {
            var timestamp = _systemTime.GetTimestamp();
            var actualTime = _systemTime.GetUtcNow();
            var selectedTime = localTime is DateTime value
                ? new DateTimeOffset(value, LocalOffset)
                : actualTime;
            var setting = new ClockSetting(selectedTime - actualTime, Guid.NewGuid());

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_statePath))!);
            string temporaryPath = _statePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(setting));
            File.Move(temporaryPath, _statePath, overwrite: true);
            _anchorTime = selectedTime;
            _anchorTimestamp = timestamp;
            _revision = setting.Revision;
        }
    }
    // =====================================================
    // END TASK: SET
    // SEARCH ID: BACKEND_PROJECT_CLOCK_PROJECT_CLOCK_SET
    // =====================================================

    // =====================================================
    // START TASK: CLOCK SETTING
    // SEARCH ID: BACKEND_PROJECT_CLOCK_PROJECT_CLOCK_CLOCK_SETTING
    // =====================================================
    // PURPOSE: Clock Setting ka application qadam chalana.
    // DATA SOURCE: Data ProjectClock ke props, state ya local scope se aata hai.
    // WORKING: DTO/record ki fields request binding ya response mapping mein use hoti hain.
    // RELATED FILES: —.
    // MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
    // =====================================================
    private sealed record ClockSetting(TimeSpan Offset, Guid Revision);
    // =====================================================
    // END TASK: CLOCK SETTING
    // SEARCH ID: BACKEND_PROJECT_CLOCK_PROJECT_CLOCK_CLOCK_SETTING
    // =====================================================
}

// =====================================================
// START TASK: CLOCK READING
// SEARCH ID: BACKEND_PROJECT_CLOCK_CLOCK_READING
// =====================================================
// PURPOSE: Clock Reading ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: DTO/record ki fields request binding ya response mapping mein use hoti hain.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
public sealed record ClockReading(DateTimeOffset LocalTime, Guid? Revision)
{
    public DateTime Now => LocalTime.DateTime;
    public DateTime Today => LocalTime.Date;
}
// =====================================================
// END TASK: CLOCK READING
// SEARCH ID: BACKEND_PROJECT_CLOCK_CLOCK_READING
// =====================================================
