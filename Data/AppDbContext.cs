using fyp2.Models;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ClockReading clock) : DbContext(options)
{
    internal ClockReading Clock { get; } = clock;

    public DbSet<ServiceItem> Services => Set<ServiceItem>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<UserProfile> Users => Set<UserProfile>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProviderPrice> ProviderPrices => Set<ProviderPrice>();
    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<ServiceProviderProfile> ServiceProviders => Set<ServiceProviderProfile>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Attendance> AttendanceRecords => Set<Attendance>();
    public DbSet<Alternate> Alternates => Set<Alternate>();
    public DbSet<OutOfStation> OutOfStationPeriods => Set<OutOfStation>();
    public DbSet<SplitService> SplitServices => Set<SplitService>();
    internal IQueryable<OutOfStation> LateVisits =>
        OutOfStationPeriods.Where(period => period.Action == "LATE" && period.Status != "CANCELLED");
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RatingEntry> Ratings => Set<RatingEntry>();
    public DbSet<SpecificRatingEntry> SpecificRatings => Set<SpecificRatingEntry>();
    public DbSet<RecommendationEntry> Recommendations => Set<RecommendationEntry>();
    public DbSet<AlternateInvitation> AlternateInvitations => Set<AlternateInvitation>();
    public DbSet<ExtraServiceRequest> ExtraServiceRequests => Set<ExtraServiceRequest>();
    public DbSet<AdvertisementPackagePurchase> AdvertisementPackagePurchases => Set<AdvertisementPackagePurchase>();
    public DbSet<AdvertisementImpression> AdvertisementImpressions => Set<AdvertisementImpression>();

    internal IQueryable<ServiceProviderProfile> BookableProviders =>
        ServiceProviders.Where(provider => Users.Any(user => user.UserId == provider.UserId && user.VisitorDepartureAt == null));

    internal IQueryable<Address> LatestAddresses =>
        Addresses.Where(address => address.AddressId == Addresses.Where(a => a.UserId == address.UserId).Max(a => a.AddressId));

    internal Task<int> LockBookableProvider(int providerId) =>
        Users.Where(user => user.VisitorDepartureAt == null
                && ServiceProviders.Any(provider => provider.ProviderId == providerId && provider.UserId == user.UserId))
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.VisitorDepartureAt, user => user.VisitorDepartureAt));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Address>().Property(a => a.Latitude).HasPrecision(10, 8);
        modelBuilder.Entity<Address>().Property(a => a.Longitude).HasPrecision(11, 8);
        modelBuilder.Entity<Address>().Property(a => a.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<UserProfile>().Property(u => u.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<UserProfile>().Property(u => u.AlertRadiusMeters).HasDefaultValue(200);
        modelBuilder.Entity<Notification>().Property(n => n.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<ProviderPrice>().Property(p => p.Price).HasPrecision(10, 2);
        modelBuilder.Entity<ServiceRequest>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<Subscription>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<Attendance>().Property(e => e.MarkedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<Attendance>().Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP").ValueGeneratedOnAddOrUpdate();
        modelBuilder.Entity<Alternate>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<OutOfStation>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<Payment>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<RatingEntry>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<SpecificRatingEntry>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<SpecificRatingEntry>().HasIndex(e => new { e.SubscriptionId, e.ServiceDate }).IsUnique();
        modelBuilder.Entity<RecommendationEntry>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<AlternateInvitation>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        modelBuilder.Entity<ExtraServiceRequest>().Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
