using fyp2.Data;
using fyp2.Repositories;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore;

// ============================================================================
// 🚀 BACKEND STARTUP (Program.cs)
// Think of this file as the "front door" and master controller of our backend.
// When you run `dotnet run`, C# reads this file first to set up the server!
// ============================================================================

var builder = WebApplication.CreateBuilder(args);

// 🌐 1. TELL THE SERVER WHERE TO LISTEN
// "0.0.0.0" means: Listen to everyone!
// This allows both your Mac (localhost) AND your physical iPhone (over Wi-Fi)
// to connect to this backend on port 5298.
builder.WebHost.UseUrls("http://0.0.0.0:5298");

// ============================================================================
// 🚦 2. CONTROLLERS & CORS (Allowing the iPhone to talk to us)
// ============================================================================
// AddControllers() tells the backend: "Look for our Controller files (like AuthController, UserController)"
builder.Services.AddControllers().AddJsonOptions(o =>
{
    // frontend expects names like subscriptionId, providerName (camelCase), also for database rows
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.DictionaryKeyPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

// CORS (Cross-Origin Resource Sharing):
// By default, web security blocks outside apps from making requests.
// This "AllowAll" policy gives our iOS app full permission to connect.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()    // Any phone or browser can connect
              .AllowAnyMethod()    // GET, POST, PUT, DELETE are all allowed
              .AllowAnyHeader();   // Any standard headers are allowed
    });
});

// ============================================================================
// 📖 3. SWAGGER (Interactive Web Documentation)
// When you open http://localhost:5298/swagger in your browser,
// Swagger gives you a visual webpage where you can test any API with 1 click!
// ============================================================================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "FYP2 Community Service API", 
        Version = "v1",
        Description = "Beginner-friendly CRUD API for SmartEntry community app"
    });
});

// ============================================================================
// 🗄️ 4. DATABASE CONNECTION FACTORY
// This helper opens connections to our local MySQL database whenever needed.
// ============================================================================
builder.Services.AddSingleton<SqlConnectionFactory>();

// ============================================================================
// 🛠️ 5. REPOSITORIES (The database helpers)
// Each repository is responsible for talking to one table in the MySQL database.
// "Scoped" means: Create a fresh copy of this helper for each request that arrives.
// ============================================================================
// ---- LINQ / EF Core (sirf test) ----
builder.Services.AddDbContext<AppDbContext>(o => o
    .UseMySql(builder.Configuration.GetConnectionString("DefaultConnection")!,
              new MySqlServerVersion(new Version(8, 0, 36)))
    .LogTo(Console.WriteLine, LogLevel.Information));   // console mein LINQ ki banayi SQL dikhegi
// builder.Services.AddScoped<UserTestRepository>();
builder.Services.AddScoped<UserRepository>();           // Reads/writes User table
builder.Services.AddScoped<ServiceRepository>();        // Reads/writes Service table
builder.Services.AddScoped<ServiceProviderRepository>();// Calculates GPS distance & shifts
builder.Services.AddScoped<ShiftRepository>();          // Reads/writes Shift schedule table
builder.Services.AddScoped<AddressRepository>();        // Reads/writes Address coordinates
builder.Services.AddScoped<CatalogRepository>();        // All functions for Product & ProviderPrice
builder.Services.AddScoped<SubscriptionRepository>();   // All functions for Subscriptions
builder.Services.AddScoped<AttendanceRepository>();     // All functions for Attendance calendar & visits
builder.Services.AddScoped<AlternateRepository>();      // All functions for Alternates (neighbours/colleagues)
builder.Services.AddScoped<OutOfStationRepository>();   // All functions for OutOfStation vacations
builder.Services.AddScoped<PaymentRepository>();        // All functions for Payment & billing calculations
builder.Services.AddScoped<NotificationRepository>();   // All functions for In-app Notifications

// Build our web app with all the configured tools above:
var app = builder.Build();

// ============================================================================
// ⚡ 6. REQUEST PIPELINE (Handling incoming traffic)
// When an iPhone sends a request, it travels through these steps in order:
// ============================================================================

// A0. Make sure the database has the columns the delivery flow needs (never stops the app if MySQL is down)
await DbMigrator.RunAsync(app.Services.GetRequiredService<SqlConnectionFactory>());

// A. Enable Swagger documentation
app.UseSwagger();
app.UseSwaggerUI();

// B. Apply our open CORS policy so the iPhone isn't blocked
app.UseCors("AllowAll");

// B2. Quick check that the backend is running: open http://localhost:5298/api/health
app.MapGet("/api/health", () => Results.Ok(new { status = "ok", time = DateTime.Now }));

// C. Route the incoming request to the matching Controller endpoint
app.MapControllers();

// D. Start listening for requests!
app.Run();
