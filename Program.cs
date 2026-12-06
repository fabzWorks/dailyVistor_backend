using fyp2.Data;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// 1. Listen on all interfaces (localhost + physical device over Wi-Fi)
builder.WebHost.UseUrls("http://0.0.0.0:5298");

// 2. Controllers (camelCase JSON responses)
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    o.JsonSerializerOptions.DictionaryKeyPolicy  = System.Text.Json.JsonNamingPolicy.CamelCase;
});

// 3. CORS – allow any origin (iOS app / web frontend)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

// 4. Swagger
builder.Services.AddEndpointsApiExplorer();
var dataProtection = builder.Services.AddDataProtection();
if (builder.Configuration.GetValue<bool>("Billing:EphemeralKeys"))
{
    dataProtection.UseEphemeralDataProtectionProvider();
}
builder.Services.AddSingleton<BillingSessions>();
builder.Services.AddHostedService<BillingReminderService>();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "FYP2 Community Service API",
        Version     = "v1",
        Description = "CRUD API for SmartEntry community app"
    });
});

// 5. EF Core – MySQL (AppDbContext is injected into every controller through its constructor)
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection")!,
        new MySqlServerVersion(new Version(8, 0, 36))
    ).LogTo(Console.WriteLine, LogLevel.Information));

// Build
var app = builder.Build();

// 6. Run DB column migrations on startup (safe to run many times; never crashes the app)
var connFactory = new SqlConnectionFactory(builder.Configuration);
await DbMigrator.RunAsync(connFactory);

// 7. Pipeline
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("AllowAll");

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", time = DateTime.Now }));
app.MapGet("/api/test", () => Results.Ok(new { message = "API is running" }));
app.MapGet("/api/my/test", () => Results.Ok(new { message = "API is running" }));
app.MapControllers();

app.Run();
