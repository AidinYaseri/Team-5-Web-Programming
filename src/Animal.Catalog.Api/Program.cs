using Animal.Catalog.Api.Authorization;
using Animal.Catalog.Api.Clients;
using Animal.Catalog.Api.ErrorHandling;
using Animal.Catalog.Api.Services;
using Animal.Catalog.Data;
using Animal.Catalog.Data.Context;
using Animal.Security;
using Microsoft.EntityFrameworkCore;

// Catalog service (Milestone 5, WI-3): pets and shelters (D1). Reads are public; changes need a staff token.
var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: health checks, telemetry, resilience and service discovery.
builder.AddServiceDefaults();

builder.Services.AddControllers();

// The catalogdb connection string comes from the AppHost (WithReference) or, started on its own, from
// appsettings.Development.json / user-secrets. "Database:Provider" = "Sqlite" is set by the AppHost on Azure only.
var connectionString = builder.Configuration.GetConnectionString("catalogdb")
    ?? throw new InvalidOperationException("Connection string 'catalogdb' is missing.");
var useSqlite = string.Equals(builder.Configuration["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
builder.Services.AddCatalogData(connectionString, useSqlite);

// Adoptions is asked before a pet is deleted (D4). Service discovery resolves the name; AddServiceDefaults gives the
// client the standard resilience handler (timeouts, and retries for GET only).
builder.Services.AddHttpClient<IAdoptionsClient, AdoptionsClient>(client => client.BaseAddress = new Uri(AdoptionsClient.BaseAddress));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICallerAccessToken, CallerAccessToken>();

// Application services. Scoped, like the DbContext they use through the repositories.
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IShelterService, ShelterService>();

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

// Resource server: token validation, scope policies and the staff role, shared by every service (Animal.Security).
// Catalog has no policy that needs a local user id, so it doesn't call AddUserIdResolver.
builder.AddAnimalSecurity();

builder.Services.AddOpenApi();

var app = builder.Build();

// SQLite gets its schema and seed data straight from the model (Azure, D8); the SQL Server container under the AppHost
// starts empty, so the migrations are applied, retrying while the container warms up.
if (useSqlite)
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.EnsureCreated();
}
else if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    const int maxAttempts = 18;
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<CatalogDbContext>().Database.Migrate();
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

// Lets the integration tests start this service with WebApplicationFactory<Program>.
public partial class Program;
