using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using WebServer.Hubs;
using WebServer.Model;
using WebServer.Model.ParanoiaCorp;
using WebServer.Model.Room;
using WebServer.Model.User;
using WebServer.Resources;
using WebServer.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure JWT
IConfigurationSection jwtSection = builder.Configuration.GetSection("Jwt");
JwtSettings jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings
{
    Issuer = "MafiaCardOSDebug",
    Audience = "MafiaCardClientDebug",
    RefreshTokenTTL = 7
};

string? jwtSecret = builder.Configuration["UserAuth:JwtSecret"]
    ?? builder.Configuration["Jwt:Secret"]
    ?? Environment.GetEnvironmentVariable("JWT_SECRET");

if(string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    if(builder.Environment.IsDevelopment())
    {
        jwtSecret = "dev-only-insecure-jwt-secret-change-me-0123456789";
    }
    else
    {
        throw new InvalidOperationException(
            "JWT_SECRET is not set(or shorter than 32 chars). Generate one with: openssl rand -base64 48");
    }
}

jwtSettings.Secret = jwtSecret;
builder.Services.Configure<JwtSettings>(jwt =>
{
    jwt.Secret = jwtSecret;
    jwt.Issuer = jwtSettings.Issuer;
    jwt.Audience = jwtSettings.Audience;
    jwt.RefreshTokenTTL = jwtSettings.RefreshTokenTTL;
});

// Reverse proxy(Caddy) support: trust X-Forwarded-* so Request.IsHttps / client IP are correct
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

// Logging
builder.Services.AddLogging(log =>
{
    log.AddDebug();
    log.AddConsole();
});

// Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        SymmetricSecurityKey ssk = new(Encoding.ASCII.GetBytes(jwtSecret));
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = ssk,
            ValidateLifetime = true
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = delegate(MessageReceivedContext context)
            {
                StringValues accessToken = context.Request.Query["accessToken"];
                PathString path = context.HttpContext.Request.Path;
                if(!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hub"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// Exception handler
builder.Services.AddExceptionHandler(options =>
{
    options.ExceptionHandler = async delegate(HttpContext context)
    {
        switch(context.Features.Get<IExceptionHandlerPathFeature>()?.Error)
        {
            case BadHttpRequestException ex:
                context.Response.StatusCode = ex.StatusCode;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new { Error = ex.Message });
                break;
            default:
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                break;
        }
    };
});

builder.Services.AddControllers().AddNewtonsoftJson();

// Configure DB Context with dynamic provider selection: SQLite or PostgreSQL
string? defaultConn = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration["UserAuth:DefaultConnection"];

if(string.IsNullOrEmpty(defaultConn) || defaultConn.Contains(".db") || defaultConn.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
{
    string sqliteConn = string.IsNullOrEmpty(defaultConn) ? "Data Source=paranoiacorp.db" : defaultConn;
    builder.Services.AddDbContext<AuthContext>(options => options.UseSqlite(sqliteConn));
}
else
{
    builder.Services.AddDbContext<AuthContext>(options => options.UseNpgsql(defaultConn));
}

// Configure SignalR
builder.Services.AddSignalR();

// Add custom services
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<ITokenService, TokenService>();
builder.Services.AddTransient<IJwtService, JwtService>();
builder.Services.AddTransient<IHallService, HallService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddSingleton<IWaitRoomRepository, RoomRepository>();

// Paranoia Corp services
builder.Services.AddSingleton<IParanoiaGameRepository, ParanoiaGameRepository>();
builder.Services.AddSingleton<GameStatsRecorder>();
builder.Services.AddTransient<IParanoiaLobbyService, ParanoiaLobbyService>();

var app = builder.Build();

RequestLocalizationOptions localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture(ParanoiaMessages.DefaultCultureName)
    .AddSupportedCultures(ParanoiaMessages.SupportedCultures.ToArray())
    .AddSupportedUICultures(ParanoiaMessages.SupportedCultures.ToArray());
localizationOptions.FallBackToParentCultures = false;
localizationOptions.FallBackToParentUICultures = false;
localizationOptions.RequestCultureProviders.Insert(0, new AcceptLanguageHeaderRequestCultureProvider());

// One-time DB schema initialisation(was previously done in every AuthContext constructor)
using(IServiceScope scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AuthContext>().EnsureSchema();
}

app.UseForwardedHeaders();
app.UseRequestLocalization(localizationOptions);
app.UseExceptionHandler();
app.UseRouting();

// Serve Web UI static files
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // Always revalidate js/css/html so players never run an old front-end against a new server
    OnPrepareResponse = ctx =>
    {
        string ext = Path.GetExtension(ctx.File.Name).ToLowerInvariant();
        if(ext is ".js" or ".css" or ".html")
        {
            ctx.Context.Response.Headers["Cache-Control"] = "no-cache";
        }
    }
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<LobbyHub>("hub/lobby", options => options.CloseOnAuthenticationExpiration = false);

// Fallback to index.html for Single Page Application
app.MapFallbackToFile("index.html");

app.Run();
Console.WriteLine("[*] Paranoia Corp Server is running.");
