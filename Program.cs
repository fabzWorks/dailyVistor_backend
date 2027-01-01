// =====================================================
// FILE: Program.cs
// PURPOSE: ASP.NET host, JSON, CORS, Swagger, dependency injection aur routes start karta hai.
// SCREEN / FEATURE: — Program
// PARENT / CALLER: —
// RELATED FRONTEND: —
// BACKEND CONTROLLER: —
// BACKEND REPOSITORY: —
// DATABASE TABLES: —
// API ENDPOINTS: —
// COMMON CHANGES: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
// =====================================================

// ASP.NET API start hoti hai. Yahan controllers aur database connection register hotay hain.

using fyp2.Data;
using fyp2.Controllers;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;

// Ye file backend ko start karti hai.
// =====================================================
// START TASK: VAR BUILDER WEB APPLICATION CREATE BUILDER ARGS
// SEARCH ID: BACKEND_PROGRAM_VAR_BUILDER_WEB_APPLICATION_CREATE_BUILDER_ARGS
// =====================================================
// PURPOSE: var builder Web Application Create Builder args ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par var builder = WebApplication.CreateBuilder(args); execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration["Authentication:KeyDirectory"] is { Length: > 0 } keyDirectory)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));

builder.Services.AddAuthentication(AdvertisementPackageController.SessionScheme)
    .AddCookie(AdvertisementPackageController.SessionScheme, options =>
    {
        options.Cookie.Name = "DailyVisitorAccount";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
// =====================================================
// END TASK: VAR BUILDER WEB APPLICATION CREATE BUILDER ARGS
// SEARCH ID: BACKEND_PROGRAM_VAR_BUILDER_WEB_APPLICATION_CREATE_BUILDER_ARGS
// =====================================================

// Agar port configure na ho, project ka default port 5298 hai.
// =====================================================
// START TASK: IF STRING IS NULL OR WHITE SPACE BUILDER CONFIGURATION URLS
// SEARCH ID: BACKEND_PROGRAM_IF_STRING_IS_NULL_OR_WHITE_SPACE_BUILDER_CONFIGURATION_URLS
// =====================================================
// PURPOSE: if string Is Null Or White Space builder Configuration urls ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par if (string.IsNullOrWhiteSpace(builder.Configuration[configuration value])) execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://0.0.0.0:5298");
}
// =====================================================
// END TASK: IF STRING IS NULL OR WHITE SPACE BUILDER CONFIGURATION URLS
// SEARCH ID: BACKEND_PROGRAM_IF_STRING_IS_NULL_OR_WHITE_SPACE_BUILDER_CONFIGURATION_URLS
// =====================================================

// Controllers API requests receive karte hain. JSON field names backend jaise rakho.
// =====================================================
// START TASK: BUILDER SERVICES ADD CONTROLLERS ADD JSON OPTIONS OPTIONS
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_CONTROLLERS_ADD_JSON_OPTIONS_OPTIONS
// =====================================================
// PURPOSE: builder Services Add Controllers Add Json Options options ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par builder.Services.AddControllers().AddJsonOptions(options => execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
});
// =====================================================
// END TASK: BUILDER SERVICES ADD CONTROLLERS ADD JSON OPTIONS OPTIONS
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_CONTROLLERS_ADD_JSON_OPTIONS_OPTIONS
// =====================================================

// CORS policy browser ko doosre address se API call karne deti hai.
// =====================================================
// START TASK: BUILDER SERVICES ADD CORS OPTIONS
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_CORS_OPTIONS
// =====================================================
// PURPOSE: builder Services Add Cors options ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par builder.Services.AddCors(options => execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
// =====================================================
// END TASK: BUILDER SERVICES ADD CORS OPTIONS
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_CORS_OPTIONS
// =====================================================

// Swagger browser mein API routes dikhata hai.
// =====================================================
// START TASK: BUILDER SERVICES ADD ENDPOINTS API EXPLORER
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_ENDPOINTS_API_EXPLORER
// =====================================================
// PURPOSE: builder Services Add Endpoints Api Explorer ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par builder.Services.AddEndpointsApiExplorer(); execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddEndpointsApiExplorer();
// =====================================================
// END TASK: BUILDER SERVICES ADD ENDPOINTS API EXPLORER
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_ENDPOINTS_API_EXPLORER
// =====================================================
// =====================================================
// START TASK: BUILDER SERVICES ADD SWAGGER GEN C
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SWAGGER_GEN_C
// =====================================================
// PURPOSE: builder Services Add Swagger Gen c ka6 application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par builder.Services.AddSwaggerGen(c => execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "FYP2 Community Service API",
        Version = "v1",
        Description = "Beginner-friendly CRUD API for SmartEntry community app"
    });
});
// =====================================================
// END TASK: BUILDER SERVICES ADD SWAGGER GEN C
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SWAGGER_GEN_C
// =====================================================

// =====================================================
// START TASK: BUILDER SERVICES ADD SINGLETON TIME PROVIDER SYSTEM
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SINGLETON_TIME_PROVIDER_SYSTEM
// =====================================================
// PURPOSE: builder Services Add Singleton Time Provider System ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Dependency register karo. Scoped object request ke andar reuse hota hai. Singleton application ke lifetime ka shared instance hota hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddSingleton(TimeProvider.System);
// =====================================================
// END TASK: BUILDER SERVICES ADD SINGLETON TIME PROVIDER SYSTEM
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SINGLETON_TIME_PROVIDER_SYSTEM
// =====================================================
// =====================================================
// START TASK: BUILDER SERVICES ADD SINGLETON PROJECT CLOCK
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SINGLETON_PROJECT_CLOCK
// =====================================================
// PURPOSE: builder Services Add Singleton Project Clock ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Dependency register karo. Scoped object request ke andar reuse hota hai. Singleton application ke lifetime ka shared instance hota hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddSingleton<ProjectClock>();
// =====================================================
// END TASK: BUILDER SERVICES ADD SINGLETON PROJECT CLOCK
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SINGLETON_PROJECT_CLOCK
// =====================================================
// =====================================================
// START TASK: BUILDER SERVICES ADD SCOPED SERVICES SERVICES GET REQUIRED SERVICE PROJECT CLOCK READ
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SCOPED_SERVICES_SERVICES_GET_REQUIRED_SERVICE_PROJECT_CLOCK_READ
// =====================================================
// PURPOSE: builder Services Add Scoped services services Get Required Service Project Clock Read ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Dependency register karo. Scoped object request ke andar reuse hota hai. Singleton application ke lifetime ka shared instance hota hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddScoped(services => services.GetRequiredService<ProjectClock>().Read());
// =====================================================
// END TASK: BUILDER SERVICES ADD SCOPED SERVICES SERVICES GET REQUIRED SERVICE PROJECT CLOCK READ
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SCOPED_SERVICES_SERVICES_GET_REQUIRED_SERVICE_PROJECT_CLOCK_READ
// =====================================================
// =====================================================
// START TASK: BUILDER SERVICES ADD SCOPED SQL CONNECTION FACTORY
// SEARCH ID: BACKEND_PROGRAM_BUILDER_SERVICES_ADD_SCOPED_SQL_CONNECTION_FACTORY
// =====================================================
// PURPOSE: builder Services Add Scoped Sql Connection Factory ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Dependency register karo. Scoped object request ke andar reuse hota hai. Singleton application ke lifetime ka shared instance hota hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
builder.Services.AddScoped<ProjectClockConnectionInterceptor>();
builder.Services.AddDbContext<AppDbContext>((services, options) => options
    .AddInterceptors(services.GetRequiredService<ProjectClockConnectionInterceptor>())
    .UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"), new MySqlServerVersion(new Version(8, 0)))
    .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
builder.Services.AddScoped<AddressController>();
builder.Services.AddScoped<AttendanceController>();
builder.Services.AddScoped<NotificationController>();
builder.Services.AddScoped<PaymentController>();
builder.Services.AddScoped<ServiceProviderController>();
builder.Services.AddScoped<SubscriptionController>();
builder.Services.AddHostedService<SubscriptionCancellationWorker>();
builder.Services.AddScoped<UserController>();

var app = builder.Build();
// =====================================================
// END TASK: VAR APP BUILDER BUILD
// SEARCH ID: BACKEND_PROGRAM_VAR_APP_BUILDER_BUILD
// =====================================================

// =====================================================
// START TASK: APP USE SWAGGER
// SEARCH ID: BACKEND_PROGRAM_APP_USE_SWAGGER
// =====================================================
// PURPOSE: app Use Swagger ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par app.UseSwagger(); execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
app.UseSwagger();
// =====================================================
// END TASK: APP USE SWAGGER
// SEARCH ID: BACKEND_PROGRAM_APP_USE_SWAGGER
// =====================================================
// =====================================================
// START TASK: APP USE SWAGGER UI
// SEARCH ID: BACKEND_PROGRAM_APP_USE_SWAGGER_UI
// =====================================================
// PURPOSE: app Use Swagger UI ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par app.UseSwaggerUI(); execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
app.UseSwaggerUI();
// =====================================================
// END TASK: APP USE SWAGGER UI
// SEARCH ID: BACKEND_PROGRAM_APP_USE_SWAGGER_UI
// =====================================================

// =====================================================
// START TASK: APP USE CORS ALLOW ALL
// SEARCH ID: BACKEND_PROGRAM_APP_USE_CORS_ALLOW_ALL
// =====================================================
// PURPOSE: app Use Cors Allow All ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Backend startup code is qadam par app.UseCors(configuration value); execute karta hai.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
// =====================================================
// END TASK: APP USE CORS ALLOW ALL
// SEARCH ID: BACKEND_PROGRAM_APP_USE_CORS_ALLOW_ALL
// =====================================================

// Controller attributes mein likhe /api routes ko ASP.NET se joro.
// =====================================================
// START TASK: APP MAP CONTROLLERS
// SEARCH ID: BACKEND_PROGRAM_APP_MAP_CONTROLLERS
// =====================================================
// PURPOSE: app Map Controllers ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Controller attributes ko HTTP route table se joro. Is ke baghair frontend ka /api URL controller tak nahin pohanchta.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
app.MapControllers();
// =====================================================
// END TASK: APP MAP CONTROLLERS
// SEARCH ID: BACKEND_PROGRAM_APP_MAP_CONTROLLERS
// =====================================================

// =====================================================
// START TASK: APP RUN
// SEARCH ID: BACKEND_PROGRAM_APP_RUN
// =====================================================
// PURPOSE: app Run ka application qadam chalana.
// DATA SOURCE: Inputs current module ke declarations aur imported dependencies se milte hain.
// WORKING: Configured web host start karo taake incoming HTTP requests handle hon.
// RELATED FILES: —.
// MODIFICATION GUIDE: Isi function/section ke caller aur return shape dekho. Nayi condition add ho to existing inputs aur empty/error cases bhi check karo.
// =====================================================
app.Run();
// =====================================================
// END TASK: APP RUN
// SEARCH ID: BACKEND_PROGRAM_APP_RUN
// =====================================================
