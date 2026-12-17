
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

using Hangfire;
using Hangfire.SqlServer;

using LifeLink.Api.Authorization;
using LifeLink.Api.BackgroundJobs;
using LifeLink.Api.Health;
using LifeLink.Api.Hubs;
using LifeLink.Api.Services;

using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Security;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Options;
using LifeLink.Application.Services;

using LifeLink.Infrastructure.AI;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Email;
using LifeLink.Infrastructure.Repositories;
using LifeLink.Infrastructure.Security;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

// --------------------------------------------------
// Helper: Normalize an Origin or Referer URL
// --------------------------------------------------

static string? NormalizeOrigin(string? value)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        return null;
    }

    if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
    {
        return null;
    }

    if (uri.Scheme != Uri.UriSchemeHttps &&
        uri.Scheme != Uri.UriSchemeHttp)
    {
        return null;
    }

    return uri.GetLeftPart(UriPartial.Authority);
}

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// 1. Register API services
// --------------------------------------------------

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();
builder.Services.AddSignalR();

// --------------------------------------------------
// 2. Application Caching
// --------------------------------------------------

builder.Services.AddMemoryCache();

builder.Services.AddSingleton<DonorCacheVersion>();

// --------------------------------------------------
// 3. Health Checks
// --------------------------------------------------

builder.Services
    .AddHealthChecks()
    .AddCheck(
        "self",
        () => HealthCheckResult.Healthy("LifeLink API is running."),
        tags: new[] { "live" })
    .AddCheck<SqlServerHealthCheck>(
        "sql-server",
        tags: new[] { "ready" });

// --------------------------------------------------
// 4. Configure CORS
// --------------------------------------------------

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (builder.Environment.IsProduction() &&
    allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "At least one production CORS origin must be configured.");
}

var trustedOrigins = allowedOrigins
    .Select(NormalizeOrigin)
    .Where(origin => origin is not null)
    .Select(origin => origin!)
    .ToHashSet(StringComparer.OrdinalIgnoreCase);

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactClient", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// --------------------------------------------------
// 5. Configure Forwarded Headers for Azure
// --------------------------------------------------

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;

    options.ForwardLimit = 1;
});

// Azure App Service must be configured to enable
// forwarded headers from its reverse proxy.
// See the Azure configuration instructions below.

// --------------------------------------------------
// 6. Configure API Rate Limiting
// --------------------------------------------------

static string GetClientIp(HttpContext context)
{
    return context.Connection.RemoteIpAddress?.ToString()
           ?? "unknown";
}

builder.Services.AddRateLimiter(options =>
{
    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;

        response.StatusCode =
            StatusCodes.Status429TooManyRequests;

        response.ContentType = "application/json";

        var retryAfterSeconds = 60;

        if (context.Lease.TryGetMetadata(
                MetadataName.RetryAfter,
                out var retryAfter))
        {
            retryAfterSeconds = Math.Max(
                1,
                (int)Math.Ceiling(retryAfter.TotalSeconds));
        }

        response.Headers.RetryAfter =
            retryAfterSeconds.ToString();

        await response.WriteAsJsonAsync(
            new
            {
                statusCode = 429,
                message = "Too many requests. Please try again later.",
                retryAfterSeconds
            },
            cancellationToken);
    };

    // General API limit: 300 requests per minute per IP.
    options.GlobalLimiter =
        PartitionedRateLimiter.Create<HttpContext, string>(
            context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    GetClientIp(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 300,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

    // Login: 5 attempts per 5 minutes per IP.
    options.AddPolicy("LoginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientIp(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Forgot password: 3 requests per hour per IP.
    options.AddPolicy("ForgotPasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientIp(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Reset password: 10 attempts per 15 minutes per IP.
    options.AddPolicy("ResetPasswordPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientIp(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Registration: 5 requests per hour per IP.
    options.AddPolicy("RegistrationPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientIp(context),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// --------------------------------------------------
// 7. Configure Database
// --------------------------------------------------

var connectionString = builder.Configuration
    .GetConnectionString("LifeLinkDb")
    ?? throw new InvalidOperationException(
        "LifeLink database connection string is not configured.");

builder.Services.AddDbContext<LifeLinkDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions => sqlOptions.UseNetTopologySuite()));

// --------------------------------------------------
// 8. Configure Hangfire
// --------------------------------------------------

builder.Services.AddHangfire(configuration =>
{
    configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseSqlServerStorage(
            connectionString,
            new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true
            });
});

builder.Services.AddHangfireServer();

builder.Services.AddScoped<BloodRequestDonorNotificationJob>();
builder.Services.AddScoped<BloodRequestExpirationJob>();

builder.Services.AddScoped<
    IBloodRequestNotificationScheduler,
    HangfireBloodRequestNotificationScheduler>();

// --------------------------------------------------
// 9. Configure JWT
// --------------------------------------------------

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

var jwtSettings = builder.Configuration
    .GetSection("JwtSettings")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "JWT settings are not configured.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey) ||
    string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
    string.IsNullOrWhiteSpace(jwtSettings.Audience) ||
    jwtSettings.ExpirationMinutes <= 0)
{
    throw new InvalidOperationException(
        "JWT configuration contains invalid values.");
}

var signingKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtSettings.SecretKey));

// --------------------------------------------------
// 10. Configure Email and Application Options
// --------------------------------------------------

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<IEmailService, MailKitEmailService>();

builder.Services.Configure<DonorCooldownOptions>(
    builder.Configuration.GetSection(
        DonorCooldownOptions.SectionName));

builder.Services.Configure<BloodRequestExpirationOptions>(
    builder.Configuration.GetSection(
        BloodRequestExpirationOptions.SectionName));

builder.Services.Configure<PasswordResetOptions>(
    builder.Configuration.GetSection(
        PasswordResetOptions.SectionName));

// --------------------------------------------------
// 11. Ollama AI Configuration
// --------------------------------------------------

builder.Services.Configure<OllamaSettings>(
    builder.Configuration.GetSection(
        OllamaSettings.SectionName));

// --------------------------------------------------
// 12. Configure Authentication
// --------------------------------------------------

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                context.Token =
                    context.Request.Cookies["LifeLinkAuth"];

                return Task.CompletedTask;
            }
        };
    });

// --------------------------------------------------
// 13. Configure Authorization
// --------------------------------------------------

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("DonorOnly", policy =>
        policy.RequireRole("Donor"));

    options.AddPolicy("RequesterOnly", policy =>
        policy.RequireRole("Requester"));

    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

// --------------------------------------------------
// 14. Register Repositories
// --------------------------------------------------

builder.Services.AddScoped<IDonorRepository, DonorRepository>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IBloodRequestRepository, BloodRequestRepository>();
builder.Services.AddScoped<IRequestResponseRepository, RequestResponseRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICityRepository, CityRepository>();
builder.Services.AddScoped<IRequesterRepository, RequesterRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<IDonorInvitationRepository, DonorInvitationRepository>();
builder.Services.AddScoped<IDonationRepository, DonationRepository>();
builder.Services.AddScoped<IDonorCooldownRepository, DonorCooldownRepository>();

// --------------------------------------------------
// 15. Register Application Services
// --------------------------------------------------

builder.Services.AddScoped<IDonorService, DonorService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IBloodRequestService, BloodRequestService>();
builder.Services.AddScoped<IRequestResponseService, RequestResponseService>();
builder.Services.AddScoped<ICityService, CityService>();
builder.Services.AddScoped<IRequesterService, RequesterService>();
builder.Services.AddScoped<INotificationService, SignalRNotificationService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<INotificationQueryService, NotificationQueryService>();
builder.Services.AddScoped<IDonorInvitationService, DonorInvitationService>();
builder.Services.AddScoped<IDonationService, DonationService>();
builder.Services.AddScoped<IChatbotService, ChatbotService>();

// AI Services
builder.Services.AddHttpClient<IBloodRequestAIService, OllamaAIProvider>();

// Donor AI Agent
builder.Services.AddScoped<IDonorAgentService, DonorAgentService>();
builder.Services.AddScoped<IDonorAgentToolService, DonorAgentToolService>();
builder.Services.AddHttpClient<IDonorAgentProvider, OllamaDonorAgentProvider>();

// --------------------------------------------------
// 16. Register Security Services
// --------------------------------------------------

builder.Services.AddScoped<IPasswordHasher, AspNetPasswordHasher>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();

// --------------------------------------------------
// 17. Build Application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// 18. Configure Blood Request Expiration Job
// --------------------------------------------------

var expirationOptions = app.Services
    .GetRequiredService<IOptions<BloodRequestExpirationOptions>>()
    .Value;

if (expirationOptions.ProcessingIntervalMinutes < 1 ||
    expirationOptions.ProcessingIntervalMinutes > 59)
{
    throw new InvalidOperationException(
        "Blood request expiration processing interval must be between 1 and 59 minutes.");
}

var recurringJobManager = app.Services
    .GetRequiredService<IRecurringJobManager>();

recurringJobManager.AddOrUpdate<BloodRequestExpirationJob>(
    "blood-request-expiration",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.MinuteInterval(
        expirationOptions.ProcessingIntervalMinutes));

// --------------------------------------------------
// 19. Configure HTTP Pipeline
// --------------------------------------------------

// Forwarded headers must run before HTTPS redirection
// and rate limiting.
app.UseForwardedHeaders();

app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("ReactClient");

// --------------------------------------------------
// 20. CSRF / Origin Validation
// --------------------------------------------------

// Browser requests with the authentication cookie must
// originate from a trusted frontend origin.
//
// Origin is preferred. Referer is used as a fallback.
// Requests without either header are rejected in production
// when they carry the authentication cookie.
//
// OPTIONS requests are excluded because they are CORS
// preflight requests.

app.Use(async (context, next) =>
{
    var method = context.Request.Method;

    var isUnsafeMethod =
        HttpMethods.IsPost(method) ||
        HttpMethods.IsPut(method) ||
        HttpMethods.IsPatch(method) ||
        HttpMethods.IsDelete(method);

    if (!isUnsafeMethod)
    {
        await next();
        return;
    }

    var originHeader = context.Request.Headers.Origin.FirstOrDefault();
    var refererHeader = context.Request.Headers.Referer.FirstOrDefault();

    var suppliedOrigin = NormalizeOrigin(
        !string.IsNullOrWhiteSpace(originHeader)
            ? originHeader
            : refererHeader);

    var hasAuthCookie =
        context.Request.Cookies.ContainsKey("LifeLinkAuth");

    if (suppliedOrigin is not null)
    {
        if (!trustedOrigins.Contains(suppliedOrigin))
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            await context.Response.WriteAsJsonAsync(new
            {
                message = "Request origin is not allowed."
            });

            return;
        }
    }
    else if (app.Environment.IsProduction() || hasAuthCookie)
    {
        context.Response.StatusCode =
            StatusCodes.Status403Forbidden;

        await context.Response.WriteAsJsonAsync(new
        {
            message = "A valid Origin or Referer header is required."
        });

        return;
    }

    await next();
});

// Rate limiter must execute after routing and forwarded
// header processing so endpoint policies and client IP
// information are available.
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// --------------------------------------------------
// 21. Hangfire Dashboard
// --------------------------------------------------

app.UseHangfireDashboard(
    "/hangfire",
    new DashboardOptions
    {
        Authorization =
        [
            new HangfireDashboardAuthorizationFilter()
        ]
    });

// --------------------------------------------------
// 22. Map Endpoints
// --------------------------------------------------

app.MapControllers();

app.MapHub<NotificationHub>("/hubs/notifications");

// --------------------------------------------------
// 23. Health Check Endpoints
// --------------------------------------------------

app.MapLifeLinkHealthChecks();

app.Run();
