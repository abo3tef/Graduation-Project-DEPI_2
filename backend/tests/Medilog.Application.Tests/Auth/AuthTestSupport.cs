using Medilog.Application.Common;
using Medilog.Application.Common.Abstractions;
using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Auth;
using Medilog.Application.Features.Auth.Validation;
using Medilog.Domain.Entities;
using Medilog.Domain.Enums;
using Medilog.Infrastructure.Persistence.Context;
using Medilog.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace Medilog.Application.Tests.Auth;

/// <summary>
/// Runs the real <see cref="AuthService"/> against a throwaway EF Core InMemory database, with the
/// real PBKDF2 hasher, a recording token issuer and a recording email service.
/// </summary>
/// <remarks>
/// The InMemory provider does not enforce the unique email indexes, so the per-table constraint is
/// asserted through configuration review; the cross-table rule is covered by the service tests.
/// Values are synthetic; no real patient or clinician data is used (AGENTS.md §5).
/// </remarks>
internal sealed class AuthFixture : IDisposable
{
    public const string Password = "Valid#Passw0rd";

    public AuthFixture()
    {
        DbContext = new MedilogDbContext(
            new DbContextOptionsBuilder<MedilogDbContext>()
                .UseInMemoryDatabase($"medilog-auth-{Guid.NewGuid():N}")
                .Options);

        Clock = new FakeTimeProvider(new DateTimeOffset(2026, 11, 14, 12, 0, 0, TimeSpan.Zero));
        Hasher = new PasswordHasher();
        TokenIssuer = new RecordingAccessTokenIssuer(Clock);
        Email = new RecordingEmailService();
        LinkBuilder = new TestAuthLinkBuilder();
        Lifetimes = new AuthTokenLifetimes();
        GoogleValidator = new FakeGoogleTokenValidator();

        TokenService = new AuthTokenService(
            DbContext,
            new SecureTokenGenerator(),
            Email,
            LinkBuilder,
            Lifetimes,
            Clock);

        Service = new AuthService(
            DbContext,
            Hasher,
            TokenIssuer,
            TokenService,
            Clock,
            GoogleValidator,
            new LoginRequestValidator(),
            new RegisterRequestValidator(),
            new VerifyEmailRequestValidator(),
            new ResendVerificationRequestValidator(),
            new ForgotPasswordRequestValidator(),
            new ResetPasswordRequestValidator(),
            new GoogleSignInRequestValidator(),
            new GoogleRegistrationRequestValidator());
    }

    public MedilogDbContext DbContext { get; }

    public FakeTimeProvider Clock { get; }

    public PasswordHasher Hasher { get; }

    public RecordingAccessTokenIssuer TokenIssuer { get; }

    public RecordingEmailService Email { get; }

    public TestAuthLinkBuilder LinkBuilder { get; }

    public AuthTokenLifetimes Lifetimes { get; }

    public AuthTokenService TokenService { get; }

    public FakeGoogleTokenValidator GoogleValidator { get; }

    public AuthService Service { get; }

    /// <summary>The raw token from the most recent email, as the user would copy it from the link.</summary>
    public string LastToken()
    {
        var message = Email.Messages[^1];
        var link = new Uri(message.Body.Split('\n', StringSplitOptions.TrimEntries)
            .First(line => line.StartsWith("https://", StringComparison.Ordinal)));

        // The verification link may also carry ?email= for the resend form; only token authorizes.
        foreach (var part in link.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair[0] == "token")
            {
                return Uri.UnescapeDataString(pair[1]);
            }
        }

        throw new InvalidOperationException("The emailed link does not contain a token.");
    }

    /// <summary>Address of the account that received the most recent email.</summary>
    public string LastRecipient() => Email.Messages[^1].To;

    public Doctor AddDoctor(
        string email = "doctor@medilog.test",
        AccountStatus status = AccountStatus.Active,
        bool verified = true,
        string? password = null)
    {
        var doctor = new Doctor
        {
            FullName = "Doctor Under Test",
            // Production always stores the normalized form (D-43); the fixture mirrors that here.
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = Hasher.Hash(password ?? Password),
            AccountStatus = status,
            EmailVerifiedAtUtc = verified ? Clock.GetUtcNow() : null,
        };

        DbContext.Doctors.Add(doctor);
        DbContext.SaveChanges();

        return doctor;
    }

    public Secretary AddSecretary(
        string email = "secretary@medilog.test",
        AccountStatus status = AccountStatus.Active,
        bool verified = true,
        string? password = null)
    {
        var secretary = new Secretary
        {
            FullName = "Secretary Under Test",
            // Production always stores the normalized form (D-43); the fixture mirrors that here.
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = Hasher.Hash(password ?? Password),
            AccountStatus = status,
            EmailVerifiedAtUtc = verified ? Clock.GetUtcNow() : null,
        };

        DbContext.Secretaries.Add(secretary);
        DbContext.SaveChanges();

        return secretary;
    }

    public Admin AddAdmin(
        string email = "admin@medilog.test",
        AccountStatus status = AccountStatus.Active,
        bool verified = true,
        string? password = null)
    {
        var admin = new Admin
        {
            FullName = "Admin Under Test",
            // Production always stores the normalized form (D-43); the fixture mirrors that here.
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = Hasher.Hash(password ?? Password),
            AccountStatus = status,
            EmailVerifiedAtUtc = verified ? Clock.GetUtcNow() : null,
        };

        DbContext.Admins.Add(admin);
        DbContext.SaveChanges();

        return admin;
    }

    public void Dispose() => DbContext.Dispose();
}

/// <summary>
/// Records the identity the service hands to the token issuer instead of producing a JWT, so tests
/// can assert the claims contract inputs without depending on token serialization.
/// </summary>
internal sealed class RecordingAccessTokenIssuer : IAccessTokenIssuer
{
    private readonly TimeProvider _clock;

    public RecordingAccessTokenIssuer(TimeProvider clock)
    {
        _clock = clock;
    }

    public List<(Guid UserId, UserRole Role, Guid? DoctorId)> Calls { get; } = [];

    public IssuedAccessToken IssueAccessToken(Guid userId, UserRole role, Guid? doctorId)
    {
        Calls.Add((userId, role, doctorId));

        return new IssuedAccessToken(
            $"test-token-{Calls.Count}",
            _clock.GetUtcNow().AddMinutes(1440));
    }
}

/// <summary>A controllable clock for deterministic expiry and timestamp assertions.</summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    public FakeTimeProvider(DateTimeOffset utcNow)
    {
        UtcNow = utcNow;
    }

    public DateTimeOffset UtcNow { get; set; }

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>
/// Captures transactional email instead of sending it, so tests can inspect the link and prove that
/// no password appears in a message.
/// </summary>
internal sealed class RecordingEmailService : IEmailService
{
    public List<EmailMessage> Messages { get; } = [];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        Messages.Add(message);

        return Task.CompletedTask;
    }
}

/// <summary>A fixed, non-secret base URL so links are deterministic in tests.</summary>
internal sealed class TestAuthLinkBuilder : IAuthLinkBuilder
{
    public const string BaseUrl = "https://app.medilog.test";

    public string BuildEmailVerificationLink(string token, string? email = null) =>
        Build("verify-email", token, email);

    public string BuildPasswordResetLink(string token) => Build("reset-password", token);

    private static string Build(string path, string token, string? email = null)
    {
        var link = $"{BaseUrl}/{path}?token={Uri.EscapeDataString(token)}";
        return string.IsNullOrWhiteSpace(email) ? link : $"{link}&email={Uri.EscapeDataString(email)}";
    }
}

/// <summary>
/// Stands in for the Firebase token validator so the Google sign-in rules can be tested without a
/// Firebase project or network access.
/// </summary>
internal sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    /// <summary>Identity returned for the next call. A null value simulates an invalid token.</summary>
    public GoogleTokenIdentity? NextIdentity { get; set; }

    public List<string> ReceivedTokens { get; } = [];

    public Task<GoogleTokenIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        ReceivedTokens.Add(idToken);

        if (NextIdentity is null)
        {
            throw new AuthenticationFailedException(
                "The Google sign-in token is not valid.",
                ErrorCodes.AuthInvalidGoogleToken);
        }

        return Task.FromResult(NextIdentity);
    }
}
