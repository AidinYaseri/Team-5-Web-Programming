using Animal.Adoptions.Api.Authorization;
using Animal.Adoptions.Api.Clients;
using Animal.Adoptions.Api.ErrorHandling;
using Animal.Adoptions.Api.Services;
using Animal.Adoptions.Data;
using Animal.Adoptions.Data.Context;
using Animal.Security;
using Microsoft.EntityFrameworkCore;

// Adoptions service (Milestone 5, WI-5): adoption applications, appointments and notifications (D1).
// Pets come from the Catalog service and the caller's user id from the Users service, both over HTTP (D4).
var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: health checks, telemetry, resilience and service discovery.
builder.AddServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddSingleton(TimeProvider.System);

// The adoptionsdb connection string comes from the AppHost (WithReference) or, started on its own, from
// appsettings.Development.json / user-secrets. "Database:Provider" = "Sqlite" is set by the AppHost on Azure only.
var connectionString = builder.Configuration.GetConnectionString("adoptionsdb")
    ?? throw new InvalidOperationException("Connection string 'adoptionsdb' is missing.");
var useSqlite = string.Equals(builder.Configuration["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
builder.Services.AddAdoptionsData(connectionString, useSqlite);

// Typed clients for the other services. Service discovery resolves the names (never a hard-coded localhost port),
// and AddServiceDefaults gives them the standard resilience handler (timeouts, and retries for GET only).
builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(client => client.BaseAddress = new Uri(CatalogClient.BaseAddress));
builder.Services.AddHttpClient<IUsersClient, UsersClient>(client => client.BaseAddress = new Uri(UsersClient.BaseAddress));

// Application services. Scoped, like the DbContext they use through the repositories.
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
// This service doesn't own users, so it asks the Users service for the caller's id with the caller's token (D4).
builder.Services.AddUserIdResolver<UsersServiceUserIdResolver>();
// The caller's own token, forwarded to Users (/me) and to Catalog when approving (D4). Never a token of this service's.
builder.Services.AddScoped<ICallerAccessToken, CallerAccessToken>();

builder.Services.AddOpenApi();

var app = builder.Build();

// Same start-up as the Milestone 4 API: SQLite gets its schema straight from the model (Azure, D8); the SQL Server
// container under the AppHost starts empty, so the migrations are applied, retrying while the container warms up.
if (useSqlite)
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AdoptionsDbContext>().Database.EnsureCreated();
}
else if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    const int maxAttempts = 18;
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AdoptionsDbContext>().Database.Migrate();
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

// Before authentication, so a Users failure while resolving the caller is also turned into 503/500.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
