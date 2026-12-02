
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Listen on all interfaces (localhost + physical device over Wi-Fi)
builder.WebHost.UseUrls("http://0.0.0.0:5298");

// 2. Controllers (camelCase JSON responses)
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy =
        System.Text.Json.JsonNamingPolicy.CamelCase;

    o.JsonSerializerOptions.DictionaryKeyPolicy =
        System.Text.Json.JsonNamingPolicy.CamelCase;
});

// 3. CORS – existing frontend compatibility
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// 4. Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FYP2 Community Service API",
        Version = "v1",
        Description = "CRUD API for SmartEntry community app"
    });
});

// 5. EF Core – MySQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection")!,
        new MySqlServerVersion(new Version(8, 0, 36))
    ).LogTo(Console.WriteLine, LogLevel.Information)
);

// 6. Password Hashing Service
builder.Services.AddScoped<
    IPasswordHasher<UserEntity>,
    PasswordHasher<UserEntity>
>();

// Build application
var app = builder.Build();

// 7. Run existing database migrations
var connFactory = new SqlConnectionFactory(builder.Configuration);
await DbMigrator.RunAsync(connFactory);

// 8. HTTP Pipeline
app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowAll");

// 9. Health check endpoints
app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    time = DateTime.Now
}));

app.MapGet("/api/test", () => Results.Ok(new
{
    message = "API is running"
}));

app.MapGet("/api/my/test", () => Results.Ok(new
{
    message = "API is running"
}));

// 10. Map controllers
app.MapControllers();

// Run application
app.Run();
