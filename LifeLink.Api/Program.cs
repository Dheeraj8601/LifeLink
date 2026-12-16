
using System.Threading.RateLimiting;
using Hangfire;
using Hangfire.SqlServer;
using LifeLink.Api.Authorization;
using LifeLink.Api.BackgroundJobs;
using LifeLink.Api.Hubs;
using LifeLink.Api.Services;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Security;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Options;
using LifeLink.Application.Services;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Email;
using LifeLink.Infrastructure.Repositories;
using LifeLink.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using LifeLink.Infrastructure.AI;
using LifeLink.Api.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// 1. Register API services
// --------------------------------------------------

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();
builder.Services.AddSignalR();

// --------------------------------------------------
// Application Caching
// --------------------------------------------------

builder.Services.AddMemoryCache();

builder.Services.AddSingleton<DonorCacheVersion>();

// --------------------------------------------------
// Health Checks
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
// 2. Configure CORS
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
// 3. Configure API Rate Limiting
// --------------------------------------------------

static string GetClientIp(HttpContext context)
{
    return context.Connection.RemoteIpAddress?.ToString()
           ?? "unknown";
}

builder.Services.AddRateLimiter(options =>
{
    // Response when a rate limit is exceeded.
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
// 4. Configure Database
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
// 5. Configure Hangfire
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
// 6. Configure JWT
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
// 7. Configure Email and Application Options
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
// Ollama AI Configuration
// --------------------------------------------------

builder.Services.Configure<OllamaSettings>(
    builder.Configuration.GetSection(
        OllamaSettings.SectionName));

// --------------------------------------------------
// 8. Configure Authentication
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
// 9. Configure Authorization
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
// 10. Register Repositories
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
// 11. Register Application Services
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
builder.Services.AddHttpClient<IBloodRequestAIService,OllamaAIProvider>();

// Donor AI Agent
builder.Services.AddScoped<IDonorAgentService, DonorAgentService>();
builder.Services.AddScoped<IDonorAgentToolService, DonorAgentToolService>();
builder.Services.AddHttpClient<IDonorAgentProvider, OllamaDonorAgentProvider>();

// --------------------------------------------------
// 12. Register Security Services
// --------------------------------------------------

builder.Services.AddScoped<IPasswordHasher, AspNetPasswordHasher>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();

// --------------------------------------------------
// 13. Build Application
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// 14. Configure Blood Request Expiration Job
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
// 15. Configure HTTP Pipeline
// --------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("ReactClient");

// Rate limiter must execute after routing so endpoint policies
// can be selected, and before the endpoint executes.
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

// --------------------------------------------------
// 16. Hangfire Dashboard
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
// 17. Map Endpoints
// --------------------------------------------------

app.MapControllers();

app.MapHub<NotificationHub>("/hubs/notifications");

// --------------------------------------------------
// Health Check Endpoints
// --------------------------------------------------

app.MapLifeLinkHealthChecks();

app.Run();
