using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using LifeLink.Api.Controllers;
using LifeLink.Application.Interfaces.Repositories;
using LifeLink.Application.Interfaces.Services;
using LifeLink.Application.Services;
using LifeLink.Infrastructure.Data;
using LifeLink.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LifeLink.Tests.Api;

public sealed class ReviewedDonorsTests : IAsyncLifetime
{
    private const string Endpoint = "/api/admin/donors/reviewed";
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await ExecuteSqlAsync(
            """
            ATTACH DATABASE ':memory:' AS dbo;
            CREATE TABLE dbo.Users (Id INTEGER PRIMARY KEY, FullName TEXT, Email TEXT, PhoneNumber TEXT);
            CREATE TABLE dbo.Cities (Id INTEGER PRIMARY KEY, Name TEXT);
            CREATE TABLE dbo.DonorProfiles (
                Id INTEGER PRIMARY KEY, UserId INTEGER, CityId INTEGER, BloodGroup TEXT,
                VerificationStatus TEXT, RejectionReason TEXT);

            INSERT INTO dbo.Users VALUES
                (1, 'Asha Rao', 'asha@example.test', '5550100'),
                (2, 'Sam Ali', 'sam@example.test', '5550101'),
                (3, 'Jo Kim', 'jo@example.test', '5550102'),
                (4, 'Mina Das', 'mina@example.test', '5550103');
            INSERT INTO dbo.Cities VALUES (1, 'Pune'), (2, 'Mumbai');
            INSERT INTO dbo.DonorProfiles VALUES
                (1, 1, 1, 'O+', 'Verified', NULL),
                (2, 2, 2, 'A-', 'Pending', NULL),
                (3, 3, 2, 'AB+', 'Rejected', 'Private reason'),
                (4, 4, 1, 'B+', 'Verified', NULL);
            """);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddControllers().AddApplicationPart(typeof(ReviewedDonorsController).Assembly);
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<LifeLinkDbContext>(_ =>
            new ReadQueryDbContext(new DbContextOptionsBuilder<LifeLinkDbContext>()
                .UseSqlite(_connection)
                .Options));
        builder.Services.AddScoped<IReviewedDonorRepository, ReviewedDonorRepository>();
        builder.Services.AddScoped<IReviewedDonorQueryService, ReviewedDonorQueryService>();

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();
        await _app.StartAsync();
        _client = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()) };
    }

    [Fact]
    public async Task Returns_only_reviewed_donors_with_the_four_requested_fields()
    {
        var page = await GetPageAsync();
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Collection(page.GetProperty("items").EnumerateArray(),
            donor => AssertDonor(donor, "Asha Rao", "O+", "Pune", "Accepted"),
            donor => AssertDonor(donor, "Jo Kim", "AB+", "Mumbai", "Rejected"),
            donor => AssertDonor(donor, "Mina Das", "B+", "Pune", "Accepted"));
    }

    [Fact]
    public async Task Filters_before_paging_and_returns_pagination_metadata()
    {
        var first = await GetPageAsync("?status=Accepted&pageSize=1");
        var second = await GetPageAsync("?status=Accepted&pageSize=1&pageNumber=2");
        var rejected = await GetPageAsync("?status=Rejected");

        Assert.Equal(2, first.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, first.GetProperty("totalPages").GetInt32());
        Assert.True(first.GetProperty("hasNextPage").GetBoolean());
        Assert.False(first.GetProperty("hasPreviousPage").GetBoolean());
        Assert.True(second.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(second.GetProperty("hasNextPage").GetBoolean());
        AssertDonor(Assert.Single(first.GetProperty("items").EnumerateArray()), "Asha Rao", "O+", "Pune", "Accepted");
        AssertDonor(Assert.Single(second.GetProperty("items").EnumerateArray()), "Mina Das", "B+", "Pune", "Accepted");
        AssertDonor(Assert.Single(rejected.GetProperty("items").EnumerateArray()), "Jo Kim", "AB+", "Mumbai", "Rejected");
    }

    [Fact]
    public async Task Returns_an_empty_page_when_only_pending_donors_exist()
    {
        await ExecuteSqlAsync("DELETE FROM dbo.DonorProfiles WHERE VerificationStatus <> 'Pending'");
        var page = await GetPageAsync();

        Assert.Empty(page.GetProperty("items").EnumerateArray());
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task Returns_an_empty_page_for_an_offset_beyond_the_results()
    {
        var page = await GetPageAsync("?pageNumber=2147483647&pageSize=100");
        Assert.Empty(page.GetProperty("items").EnumerateArray());
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("Requester", HttpStatusCode.Forbidden)]
    [InlineData("Donor", HttpStatusCode.Forbidden)]
    public async Task Requires_an_authenticated_admin(string? role, HttpStatusCode expected)
    {
        using var request = CreateRequest(Endpoint, role);
        using var response = await _client.SendAsync(request);
        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("?status=Pending")]
    [InlineData("?status=Verified")]
    [InlineData("?pageNumber=0")]
    [InlineData("?pageSize=101")]
    public async Task Rejects_unsupported_filters_and_page_values(string query)
    {
        using var request = CreateRequest(Endpoint + query, "Admin");
        using var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<JsonElement> GetPageAsync(string query = "")
    {
        using var request = CreateRequest(Endpoint + query, "Admin");
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static HttpRequestMessage CreateRequest(string path, string? role)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (role is not null)
            request.Headers.Add("Test-Role", role);
        return request;
    }

    private static void AssertDonor(JsonElement donor, string name, string bloodGroup, string place, string status)
    {
        Assert.Equal(new[] { "bloodGroup", "name", "place", "status" },
            donor.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal(name, donor.GetProperty("name").GetString());
        Assert.Equal(bloodGroup, donor.GetProperty("bloodGroup").GetString());
        Assert.Equal(place, donor.GetProperty("place").GetString());
        Assert.Equal(status, donor.GetProperty("status").GetString());
    }

    private async Task ExecuteSqlAsync(string sql)
    {
        await using var command = _connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null)
            await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    // The raw query uses no mapped entities. SQLite only needs the tables it reads.
    private sealed class ReadQueryDbContext(DbContextOptions<LifeLinkDbContext> options)
        : LifeLinkDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes().ToList())
                modelBuilder.Ignore(entity.ClrType);
        }
    }

    private sealed class TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("Test-Role", out var role))
                return Task.FromResult(AuthenticateResult.NoResult());

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, role.ToString())], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
