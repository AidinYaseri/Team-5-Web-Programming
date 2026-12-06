using Animal.Security;
using Animal.Users.Api.Authorization;
using Animal.Users.Api.ErrorHandling;
using Animal.Users.Api.Services;
using Animal.Users.Data;
using Animal.Users.Data.Context;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: /health and /alive, telemetry, resilience and service discovery (Milestone 5).
builder.AddServiceDefaults();

// Token validation, scope policies and the current user, shared by every service (Animal.Security).
builder.AddAnimalSecurity();
// This service owns the Users table, so it maps the token's sub to the local user id itself (D4).
builder.Services.AddUserIdResolver<RepositoryUserIdResolver>();

builder.Services.AddControllers();

// SQLite. Under the AppHost the file lives on the users-data volume (a local store when running,
// an Azure Files share mounted at /data when deployed); on its own it uses the connection string.
var dataDirectory = builder.Configuration["USERS_DATA_DIR"];
var connectionString = string.IsNullOrWhiteSpace(dataDirectory)
    ? builder.Configuration.GetConnectionString("UsersDb")
        ?? throw new InvalidOperationException("Connection string 'UsersDb' is missing.")
    : $"Data Source={Path.Combine(dataDirectory, "users.db")}";
builder.Services.AddAnimalUsersData(connectionString);

builder.Services.AddScoped<IUserService, UserService>();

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

builder.Services.AddOpenApi();

var app = builder.Build();

// The AppHost sets Database:MigrateOnStartup because the database starts empty, the same setup as the API.
// It stays off otherwise, so the tests (in-memory SQLite) and a manually managed database are left alone.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<UsersDbContext>().Database.Migrate();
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

public partial class Program;
