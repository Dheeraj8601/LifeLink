using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LifeLink.Api.Health;

public static class HealthCheckEndpointExtensions
{
    public static IEndpointRouteBuilder MapLifeLinkHealthChecks(
        this IEndpointRouteBuilder endpoints)
    {
        // Readiness: API and SQL Server.
        endpoints.MapHealthChecks(
            "/health",
            new HealthCheckOptions
            {
                Predicate = _ => true,
                ResponseWriter = WriteResponseAsync
            });

        // Liveness: confirms that the API process is running.
        endpoints.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("live"),
                ResponseWriter = WriteResponseAsync
            });

        return endpoints;
    }

    private static async Task WriteResponseAsync(
        HttpContext context,
        HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = report.Status.ToString(),
            totalDuration = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                duration = entry.Value.Duration.TotalMilliseconds
            })
        };

        await context.Response.WriteAsJsonAsync(
            response,
            context.RequestAborted);
    }
}