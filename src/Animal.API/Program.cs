using Animal.API.Authorization;
using Animal.API.ErrorHandling;
using Animal.API.Services;
using Animal.Data;
using Animal.Data.Context;
using Animal.Security;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: health checks, telemetry, resilience and service discovery (Milestone 5).
builder.AddServiceDefaults();

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSingleton(TimeProvider.System);

// Only needed if a browser calls the API directly; the Blazor client calls it from its server.
var clientOrigin = builder.Configuration["Cors:ClientOrigin"];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (!string.IsNullOrWhiteSpace(clientOrigin))
    {
        policy.WithOrigins(clientOrigin).AllowAnyHeader().AllowAnyMethod();
    }
}));

// LocalDB in Development. Override with user-secrets or the ConnectionStrings__AnimalDb environment variable.
var connectionString = builder.Configuration.GetConnectionString("AnimalDb")
    ?? throw new InvalidOperationException("Connection string 'AnimalDb' is missing.");
// "Database:Provider" = "Sqlite" is set by the AppHost on Azure only (see AppHost.cs).
var useSqlite = string.Equals(builder.Configuration["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
builder.Services.AddAnimalData(connectionString, useSqlite);

// Application services. Scoped, like the DbContext they use through the repositories.
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IShelterService, ShelterService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IProfilePictureService, ProfilePictureService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IAdoptionService, AdoptionService>();

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions.Remove("exception");
        context.ProblemDetails.Extensions.Remove("stackTrace");
    };
});
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();

// Resource server: token validation, scope policies and the current user, shared by every service (Animal.Security).
builder.AddAnimalSecurity();
// This service owns the Users table, so it maps the token's sub to the local user id itself.
builder.Services.AddUserIdResolver<RepositoryUserIdResolver>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// The AppHost sets Database:MigrateOnStartup because its SQL container starts empty. It stays off otherwise,
// so the tests (in-memory SQLite) and a manually managed database are left alone.
// The SQL Server container can take a moment to accept connections after it reports started, so it tries for
// about 3 minutes before giving up.
if (useSqlite)
{
    // The migrations are written for SQL Server, so SQLite gets its schema and seed data (shelters and pets)
    // straight from the model, the same way the integration tests do.
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AnimalDbContext>().Database.EnsureCreated();
}
else if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    const int maxAttempts = 18;
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AnimalDbContext>().Database.Migrate();
            break;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            app.Logger.LogWarning("Database migration attempt {Attempt} of {Max} failed ({Error}). Retrying in 10 seconds.",
                attempt, maxAttempts, ex.Message);
            Thread.Sleep(TimeSpan.FromSeconds(10));
        }
    }
}

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
