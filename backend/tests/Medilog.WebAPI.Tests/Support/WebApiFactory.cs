using Medilog.Application.Common.Security;
using Medilog.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Medilog.WebAPI.Tests.Support;

/// <summary>
/// Hosts the real WebAPI pipeline for integration tests (decision D-19).
/// </summary>
/// <remarks>
/// Only the database registration and the default authentication scheme are replaced. In
/// particular <c>IApplicationDbContext</c> is intentionally left untouched, so every request also
/// proves that the production Infrastructure registration (D-21) resolves the concrete context.
/// </remarks>
public sealed class WebApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Non-secret test signing key. The real key is never committed; a test host only needs any
    /// key of at least 32 bytes to exercise the real issuer and validator.
    /// </summary>
    public const string TestSigningKey = "medilog-integration-test-signing-key-0123456789";

    private readonly string _databaseName = $"medilog-webapi-tests-{Guid.NewGuid():N}";
    private readonly bool _useTestAuthentication;
    private readonly Action<IServiceCollection>? _configureTestServices;

    /// <param name="useTestAuthentication">
    /// <c>true</c> (default) replaces the authentication scheme with <see cref="TestAuthHandler"/>.
    /// <c>false</c> keeps the real JWT bearer handler, which is required by tests that must prove a
    /// token issued by <c>/api/auth</c> is accepted (F6-C1).
    /// </param>
    /// <param name="configureTestServices">
    /// Optional extra registrations applied last, so a test can replace a port such as
    /// <c>IEmailService</c> without changing the production pipeline.
    /// </param>
    public WebApiFactory(
        bool useTestAuthentication = true,
        Action<IServiceCollection>? configureTestServices = null)
    {
        _useTestAuthentication = useTestAuthentication;
        _configureTestServices = configureTestServices;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "medilog-tests",
                ["Jwt:Audience"] = "medilog-tests-client",
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:AccessTokenMinutes"] = "1440",
                ["Seed:Enabled"] = "false",
                ["Stripe:SecretKey"] = "sk_test_medilog_integration_tests",
                ["Stripe:WebhookSecret"] = "whsec_medilog_integration_tests",
                ["Stripe:FrontendBaseUrl"] = "http://localhost:3000",

                // The test host uses an in-memory database; there is no schema to migrate.
                ["Database:ApplyMigrationsOnStartup"] = "false",
            }));

        builder.ConfigureTestServices(services =>
        {
            // Remove the MySQL registration (and every options configuration that goes with it)
            // before the first resolve, otherwise the missing development connection string throws.
            services.RemoveAll<MedilogDbContext>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<DbContextOptions<MedilogDbContext>>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<MedilogDbContext>));

            services.AddDbContext<MedilogDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            if (_useTestAuthentication)
            {
                services
                    .AddAuthentication(options =>
                    {
                        options.DefaultScheme = TestAuthHandler.SchemeName;
                        options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.SchemeName,
                        _ => { });
            }

            _configureTestServices?.Invoke(services);
        });
    }

    /// <summary>Creates a client that sends the test identity headers instead of a bearer token.</summary>
    public HttpClient CreateClientFor(Guid? userId, string? role = Roles.Doctor)
    {
        var client = CreateClient();

        if (userId is { } id)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, id.ToString());
        }

        if (role is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role);
        }

        return client;
    }

    /// <summary>Writes synthetic entities into the throwaway database (no real patient data).</summary>
    public async Task SeedAsync(Action<MedilogDbContext> seed)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MedilogDbContext>();

        seed(dbContext);
        await dbContext.SaveChangesAsync();
    }

    /// <summary>Seeds one doctor, one of their patients and one visit owned by that doctor.</summary>
    public async Task<(Guid DoctorId, Guid PatientId, Guid VisitId)> SeedVisitAsync()
    {
        var doctorId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var visitId = Guid.NewGuid();

        await SeedAsync(db =>
        {
            db.Add(ApiData.Doctor(doctorId));
            db.Add(ApiData.Patient(patientId, doctorId));
            db.Add(ApiData.Visit(visitId, patientId, doctorId));
        });

        return (doctorId, patientId, visitId);
    }
}
