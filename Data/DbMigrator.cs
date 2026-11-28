using Dapper;
using System.Data;

namespace fyp2.Data
{
    // ============================================================================
    // Runs every time the backend starts. It adds the columns/values the delivery
    // flow needs (resident instructions, "10 min away" marker, ON_THE_WAY status),
    // so nobody has to run a .sql file by hand. Safe to run many times.
    // If MySQL is down the backend still starts - the error is only printed.
    // ============================================================================
    public static class DbMigrator
    {
        public static async Task RunAsync(SqlConnectionFactory factory)
        {
            try
            {
                using IDbConnection conn = factory.CreateConnection();
                conn.Open();

                await AddColumn(conn, "Attendance", "resident_note", "VARCHAR(500) NULL");
                await AddColumn(conn, "Attendance", "near_notified_at", "DATETIME NULL");
                await AddColumn(conn, "Attendance", "arrived_at", "DATETIME NULL");

                try
                {
                    await conn.ExecuteAsync(@"ALTER TABLE Attendance MODIFY visit_status
                        ENUM('UPCOMING','ON_THE_WAY','ARRIVED','APPROVED','COMPLETED','DECLINED','REQUESTED','COUNTER_OFFER')
                        NOT NULL DEFAULT 'UPCOMING'");
                }
                catch (Exception ex) { Console.WriteLine("[DB] visit_status update skipped: " + ex.Message); }

                Console.WriteLine("[DB] Connected to MySQL - delivery columns are ready.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[DB] !!! MySQL se connection nahi hua: " + ex.Message);
                Console.WriteLine("[DB] !!! MySQL chalayen aur backend/appsettings.json mein password check karein.");
            }
        }

        private static async Task AddColumn(IDbConnection conn, string table, string column, string definition)
        {
            int exists = await conn.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM information_schema.COLUMNS
                  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND COLUMN_NAME = @column",
                new { table, column });
            if (exists == 0)
                await conn.ExecuteAsync($"ALTER TABLE `{table}` ADD COLUMN `{column}` {definition}");
        }
    }
}
