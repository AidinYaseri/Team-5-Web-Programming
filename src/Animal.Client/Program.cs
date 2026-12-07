using Animal.Client.Components;
using Animal.Client.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: health checks, telemetry, resilience and service discovery (Milestone 5).
builder.AddServiceDefaults();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();

var authority = builder.Configuration["Authentication:Authority"];
var clientId = builder.Configuration["Authentication:ClientId"];
var identityConfigured = !string.IsNullOrWhiteSpace(authority) && !string.IsNullOrWhiteSpace(clientId);
var authentication = builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    if (identityConfigured)
    {
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    }
}).AddCookie(options =>
{
    // The cookie only holds a session key; the session and its tokens (SaveTokens = true) stay on the server.
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    // No sliding: the session can't outlive the access token it carries (decision D5). Signing in again is
    // silent while the Keycloak session is still active.
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = false;
    options.Events.OnValidatePrincipal = context => AuthCookieEvents.RejectIfAccessTokenExpired(
        context, context.HttpContext.RequestServices.GetRequiredService<TimeProvider>());
});

if (identityConfigured)
{
    authentication.AddOpenIdConnect(options =>
    {
        options.Authority = authority;
        options.ClientId = clientId;
        // The local Keycloak runs on plain http, which is only allowed in Development (same rule as the API).
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        // Keep this value in user-secrets or an environment variable; it is only used server-side.
        options.ClientSecret = builder.Configuration["Authentication:ClientSecret"];
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.Scope.Clear();
        foreach (var scope in (builder.Configuration["Authentication:Scopes"] ??
                     "openid profile pets.write shelters.write users.read users.write adoptions.read adoptions.write adoptions.review appointments.read appointments.write notifications.read")
                     .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            options.Scope.Add(scope);
        }
    });
}

builder.Services.AddAuthorization();
// Sessions live on the server; the cookie only carries the session key (see InMemoryTicketStore).
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ITicketStore, InMemoryTicketStore>();
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<ITicketStore>((options, store) => options.SessionStore = store);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AccessTokenProvider>();
builder.Services.AddScoped<NotificationCountState>();
builder.Services.AddTransient<AccessTokenHandler>();

// Each typed client calls the service that owns its data (D1), found through service discovery (WI-6).
// Every one attaches the signed-in user's access token from the server-side session (AccessTokenHandler);
// the browser never sees it (Milestone 4, D4). Public pages still work signed out.
builder.Services.AddHttpClient<PetsApiClient>(client => client.BaseAddress = ServiceAddresses.Catalog)
    .AddHttpMessageHandler<AccessTokenHandler>();
builder.Services.AddHttpClient<SheltersApiClient>(client => client.BaseAddress = ServiceAddresses.Catalog)
    .AddHttpMessageHandler<AccessTokenHandler>();
builder.Services.AddHttpClient<UsersApiClient>(client => client.BaseAddress = ServiceAddresses.Users)
    .AddHttpMessageHandler<AccessTokenHandler>();
builder.Services.AddHttpClient<NotificationsApiClient>(client => client.BaseAddress = ServiceAddresses.Adoptions)
    .AddHttpMessageHandler<AccessTokenHandler>();
builder.Services.AddHttpClient<AppointmentsApiClient>(client => client.BaseAddress = ServiceAddresses.Adoptions)
    .AddHttpMessageHandler<AccessTokenHandler>();
builder.Services.AddHttpClient<AdoptionsApiClient>(client => client.BaseAddress = ServiceAddresses.Adoptions)
    .AddHttpMessageHandler<AccessTokenHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapGet("/auth/login", async (HttpContext context) =>
{
    if (!identityConfigured)
    {
        return Results.Problem("Set Authentication:Authority and Authentication:ClientId to enable sign-in.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    await context.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme, new AuthenticationProperties { RedirectUri = "/pets" });
    return Results.Empty;
}).AllowAnonymous();

app.MapPost("/auth/logout", async (HttpContext context) =>
{
    await context.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
        .ValidateRequestAsync(context);
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    if (identityConfigured)
    {
        await context.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme, new AuthenticationProperties { RedirectUri = "/" });
    }
    else
    {
        context.Response.Redirect("/");
    }
}).AllowAnonymous();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();
app.Run();
