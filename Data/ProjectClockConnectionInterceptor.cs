using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace fyp2.Data;

public sealed class ProjectClockConnectionInterceptor(ClockReading clock) : DbConnectionInterceptor
{
    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SET SESSION time_zone = @timeZone, timestamp = @unixTime;";
        var timeZone = command.CreateParameter();
        timeZone.ParameterName = "@timeZone";
        timeZone.Value = ProjectClock.SqlTimeZone;
        command.Parameters.Add(timeZone);
        var unixTime = command.CreateParameter();
        unixTime.ParameterName = "@unixTime";
        unixTime.Value = clock.LocalTime.ToUnixTimeSeconds();
        command.Parameters.Add(unixTime);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
