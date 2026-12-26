using System.Text.Json.Serialization;
using AirlineReservation.Application.Common.Models;
using Microsoft.Extensions.Options;
using AirlineReservation.API.Extensions;
using AirlineReservation.API.Middlewares;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Extensions;
using AirlineReservation.Infrastructure.Context;
using AirlineReservation.Infrastructure.Data;
using AirlineReservation.Infrastructure.Extensions;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Fail-fast validation of configured business time zone
var configuredTimeZone = builder.Configuration["Business:TimeZone"] ?? "Asia/Baku";
TimeZoneHelper.GetRequiredTimeZone(configuredTimeZone);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Enums only by name: a number such as "status": 99 is rejected instead of being stored as "99"
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    })
    // Model binding errors (bad JSON, wrong types) use the same ApiResponse shape as validation errors
    .AddApiResponseModelValidation();

// Configure CORS for Client Web App
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000", "https://localhost:3000", "http://localhost:3001", "https://localhost:3001"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowClient", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1"));
        }
        else
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Register Application Services (MediatR CQRS, Riok.Mapperly, IBusinessTime)
builder.Services.AddApplicationServices();
builder.Services.AddOptions<PricingSettings>()
    .Bind(builder.Configuration.GetSection(PricingSettings.SectionName))
    .Validate(
        settings => settings.IsValid(out _),
        "Invalid Pricing configuration: WindowFee, AisleFee, and LastMinuteDays must be >= 0, and LastMinuteMultiplier must be >= 1.0.")
    .ValidateOnStart();
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<PricingSettings>>().Value);

builder.Services.AddOptions<HoldSettings>()
    .Bind(builder.Configuration.GetSection(HoldSettings.SectionName))
    .Validate(
        settings => settings.IsValid(out _),
        "Invalid Hold configuration: Minutes and CleanupSeconds must be > 0.")
    .ValidateOnStart();
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<HoldSettings>>().Value);

// Register Infrastructure Services (EF Core, Repositories, Unit of Work, Identity)
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddLoginRateLimiting();

builder.Services.AddSwaggerAndScalarOpenApi();

var app = builder.Build();

// Global Exception Handling Middleware
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

// Apply migrations and seed data on startup (in Development)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        Console.WriteLine("Applying EF Core migrations...");
        await dbContext.Database.MigrateAsync();

        Console.WriteLine("Seeding initial aviation data...");
        await AppDbContextSeed.SeedAsync(dbContext, app.Configuration, app.Logger);

        Console.WriteLine("Seeding identity roles and admin user...");
        await AppDbContextSeed.SeedIdentityAsync(scope.ServiceProvider, app.Configuration, app.Logger);

        Console.WriteLine("Seeding demo data for dashboard charts...");
        await DemoDataSeeder.SeedDemoBookingsAsync(dbContext, app.Logger, scope.ServiceProvider, app.Configuration);
        await DemoDataSeeder.SeedLiveTrackingDemoFlightAsync(dbContext, app.Logger);

        Console.WriteLine("Database migrated and seeded successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database migration/seeding error: {ex.Message}");
    }
}

// Configure the HTTP request pipeline.
// API docs: always on in Development, elsewhere only when Scalar:Enabled is true.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Scalar:Enabled"))
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Airline Reservation API")
               .WithTheme(ScalarTheme.Moon)
               .AddPreferredSecuritySchemes("Bearer");
    });
}

app.UseCors("AllowClient");

// The rate limiter runs after authentication so per-user policies (holds, reviews) can read the user id
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
