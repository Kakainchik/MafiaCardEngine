using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using WebServer.Converters;
using WebServer.Filters;
using WebServer.Hubs;
using WebServer.Model;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Model.Room;
using WebServer.Model.User;
using WebServer.Services;
using WebServer.Services.ParanoiaCorp;
using WebServer.Shared;
using WebServer.Shared.ParanoiaCorp.Model;

var builder = WebApplication.CreateBuilder(args);

// Configure JWT
IConfigurationSection jwtSection = builder.Configuration.GetSection("Jwt");
string jwtIssuer = jwtSection["Issuer"]
    ?? throw new InvalidOperationException("Configuration value 'Jwt:Issuer' is missing.");
string jwtAudience = jwtSection["Audience"]
    ?? throw new InvalidOperationException("Configuration value 'Jwt:Audience' is missing.");
string jwtRefreshTokenTTL = jwtSection["RefreshTokenTTL"]
    ?? throw new InvalidOperationException("Configuration value 'Jwt:RefreshTokenTTL' is missing.");

string jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Secret value 'Jwt:Secret' is missing.");

if(string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    throw new InvalidOperationException(
        "JWT secret is not set(or shorter than 32 chars). Generate one with: openssl rand -base64 48");
}

builder.Services.Configure<JwtSettings>(jwt =>
{
    jwt.Secret = jwtSecret;
    jwt.Issuer = jwtIssuer;
    jwt.Audience = jwtAudience;
    jwt.RefreshTokenTTL = int.Parse(jwtRefreshTokenTTL);
});

// Configure admin settings
AdminSettings adminSettings = builder.Configuration.GetSection("Admin").Get<AdminSettings>()
    ?? throw new InvalidOperationException("Secret value 'Admin' is missing.");

builder.Services.Configure<AdminSettings>(admin =>
{
    admin.InviteCode = adminSettings.InviteCode;
    admin.Username = adminSettings.Username;
    admin.Password = adminSettings.Password;
});

builder.Services.AddOptions<StorageOptions>()
    .BindConfiguration(StorageOptions.SECTION_NAME)
    .ValidateDataAnnotations()
    .Validate(options =>
    {
        try
        {
            string fullPath = Path.GetFullPath(options.AvatarDir);
            Directory.CreateDirectory(fullPath);
            return true;
        }
        catch
        {
            return false;
        }
    }, "Storage:AvatarDir must be a valid, writable directory path.")
    .ValidateOnStart();

// Reverse proxy (Caddy) support: trust X-Forwarded-* so Request.IsHttps / client IP are correct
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
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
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
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("NotGuest", policy =>
    {
        policy.RequireAuthenticatedUser()
            .RequireAssertion(context => !context.User.IsInRole("Guest"));
    });
});

// Exception handler
builder.Services.AddExceptionHandler(options =>
{
    options.ExceptionHandler = async delegate(HttpContext context)
    {
        switch(context.Features.Get<IExceptionHandlerPathFeature>()?.Error)
        {
            case BadHttpRequestException ex:
                context.Response.StatusCode = ex.StatusCode;
                await context.Response.WriteAsync(ex.Message);
                break;
            case UnauthorizedAccessException ex:
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync(ex.Message);
                break;
            default:
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                break;
        }
    };
});

builder.Services.AddControllers()
    .AddNewtonsoftJson(options =>
    {
        options.SerializerSettings.Converters.Add(new PlayerActionJsonConverter());
    });

// Configure DB Context with dynamic provider selection: SQLite or PostgreSQL
string? defaultConn = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configuration value 'DefaultConnection' is missing.");

if(builder.Environment.IsDevelopment())
{
    // Run development with SQLite
    builder.Services.AddDbContext<AuthContext>(options => options.UseSqlite(defaultConn));
}
else
{
    string? dbType = builder.Configuration.GetSection("Storage")["DatabaseType"];
    switch(dbType)
    {
        case "SQLite":
        {
            builder.Services.AddDbContext<AuthContext>(options => options.UseSqlite(defaultConn));
            break;
        }
        case "Npgsql":
        {
            builder.Services.AddDbContext<AuthContext>(options => options.UseNpgsql(defaultConn));
            break;
        }
        default:
        {
            throw new InvalidOperationException("Configuration value 'Storage:DatabaseType' is missing.");
        }
    }
}

// Configure SignalR
builder.Services.AddSignalR();

// Add custom services
builder.Services.AddTransient<AvatarStorageService>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<ITokenService, TokenService>();
builder.Services.AddTransient<IJwtService, JwtService>();
builder.Services.AddTransient<IHallService, HallService>();
builder.Services.AddTransient<IRoomService, RoomService>();
builder.Services.AddSingleton<RoomConnectionTracker>();
builder.Services.AddTransient<IParanoiaService, ParanoiaService>();
builder.Services.AddTransient<IGameHubRouteFactory, GameHubRouteFactory>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddScoped<IGameRequestContext, GameRequestContext>();
builder.Services.AddScoped<GameRequestContext>();
builder.Services.AddScoped<IGameRequestContext>(
    serviceProvider => serviceProvider.GetRequiredService<GameRequestContext>());
builder.Services.AddScoped<GameRequestFilter>();
builder.Services.AddPlayerActionHandlers(typeof(DirectorBoardService).Assembly);
builder.Services.AddPlayerActionHandlers(typeof(GameFlowService).Assembly);
builder.Services.AddPlayerActionHandlers(typeof(OvertimeService).Assembly);
builder.Services.AddSingleton<IGuestRepository, GuestRepository>();
builder.Services.AddSingleton<IRoomRepository, RoomRepository>();

// Paranoia services
builder.Services.AddSingleton<ParanoiaSessionRepository>();
builder.Services.AddSingleton<IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation>>(
    sp => sp.GetRequiredService<ParanoiaSessionRepository>());
builder.Services.AddKeyedSingleton<IGameSessionRepository>(
    GameSignature.PARANOIA_CORP, (sp, _) => sp.GetRequiredService<ParanoiaSessionRepository>());

var app = builder.Build();

RequestLocalizationOptions localizationOptions = new RequestLocalizationOptions()
    .SetDefaultCulture("en-US")
    .AddSupportedCultures("ru-RU")
    .AddSupportedUICultures("ru-RU");
localizationOptions.FallBackToParentCultures = false;
localizationOptions.FallBackToParentUICultures = false;
localizationOptions.RequestCultureProviders.Insert(0, new AcceptLanguageHeaderRequestCultureProvider());

// One-time DB schema initialisation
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
app.MapHub<RoomHub>("hub/room", options => options.CloseOnAuthenticationExpiration = false);
app.MapHub<ParanoiaHub>("hub/paranoia", options => options.CloseOnAuthenticationExpiration = false);

// Fallback to index.html for Single Page Application
app.MapFallbackToFile("index.html");

app.Run();