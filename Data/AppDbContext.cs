using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace fyp2.Data
{
    // =====================================================================================
    //  AppDbContext = database se baat karne ki EK hi jagah.
    //
    //  * Naya table aaye to bas yahan ek DbSet ki line add karo (aur Models/ mein uski file).
    //  * Database ka address (connection string) bhi sirf yahan se padha jata hai,
    //    isliye har controller/file mein dobara kuch likhna nahi padta.
    //  * Controller mein istemal:    constructor mein  public XController(AppDbContext context) { db = context; }  phir  db.Users...
    //                                var users = db.Users.Where(u => u.Role == "RESIDENT").ToList();
    // =====================================================================================
    public class AppDbContext : DbContext
    {
        public AppDbContext() { }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ---- Saare tables (16) ----
        public DbSet<UserEntity> Users => Set<UserEntity>();
        public DbSet<ServiceEntity> Services => Set<ServiceEntity>();
        public DbSet<ServiceProviderEntity> ServiceProviders => Set<ServiceProviderEntity>();
        public DbSet<ShiftEntity> Shifts => Set<ShiftEntity>();
        public DbSet<AddressEntity> Addresses => Set<AddressEntity>();
        public DbSet<ProductEntity> Products => Set<ProductEntity>();
        public DbSet<ProviderPriceEntity> ProviderPrices => Set<ProviderPriceEntity>();
        public DbSet<ServiceRequestEntity> ServiceRequests => Set<ServiceRequestEntity>();
        public DbSet<SubscriptionEntity> Subscriptions => Set<SubscriptionEntity>();
        public DbSet<AttendanceEntity> Attendances => Set<AttendanceEntity>();
        public DbSet<AlternateEntity> Alternates => Set<AlternateEntity>();
        public DbSet<OutOfStationEntity> OutOfStations => Set<OutOfStationEntity>();
        public DbSet<AlternateInvitationEntity> AlternateInvitations => Set<AlternateInvitationEntity>();
        public DbSet<OutOfStationDecisionEntity> OutOfStationDecisions => Set<OutOfStationDecisionEntity>();
        public DbSet<PaymentEntity> Payments => Set<PaymentEntity>();
        public DbSet<PaymentCycleEntity> PaymentCycles => Set<PaymentCycleEntity>();
        public DbSet<NotificationEntity> Notifications => Set<NotificationEntity>();

        // Connection string appsettings.json se (ya ConnectionStrings__DefaultConnection
        // environment variable se, jaise cloud database ke liye) EK baar padhi jati hai.
        private static string? _connectionString;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (optionsBuilder.IsConfigured)
            {
                return;   // Program.cs ne pehle hi settings de di hon to unhi ko use karo
            }

            if (_connectionString == null)
            {
                string folder = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"))
                    ? Directory.GetCurrentDirectory()
                    : AppContext.BaseDirectory;

                var config = new ConfigurationBuilder()
                    .SetBasePath(folder)
                    .AddJsonFile("appsettings.json")
                    .AddEnvironmentVariables()
                    .Build();

                _connectionString = config.GetConnectionString("DefaultConnection")!;
            }

            optionsBuilder.UseMySql(_connectionString, new MySqlServerVersion(new Version(8, 0, 36)));

            // Console mein LINQ ki banayi SQL dekhni ho to neeche wali line se "//" hata do:
            // optionsBuilder.LogTo(Console.WriteLine, LogLevel.Information);
        }
    }
}
