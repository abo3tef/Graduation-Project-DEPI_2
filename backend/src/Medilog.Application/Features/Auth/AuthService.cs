using System.Security.Cryptography;
using FluentValidation;
using Medilog.Application.Common;
using Medilog.Application.Common.Abstractions;
using Medilog.Application.Common.Exceptions;
using Medilog.Application.Common.Validation;
using Medilog.Application.Features.Auth.Contracts;
using Medilog.Domain.Entities;
using Medilog.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Medilog.Application.Features.Auth;

/// <summary>
/// Sign-in, registration, email-verification and password-recovery use cases
/// (F6-C1-T3/T4/T6/T7).
/// </summary>
/// <remarks>
/// <para>
/// A session's role, account id and doctor id come from the stored account. A selected role is
/// accepted only when creating a new account through the closed Doctor/Secretary allow-list.
/// Unknown email and wrong password produce the same exception during password sign-in.
/// </para>
/// <para>
/// Only the password check is expensive; account state is checked afterwards so an inactive or
/// unverified account is only revealed to a caller who knows the correct password.
/// </para>
/// <para>
/// Password and new Google registrations are inactive and unverified until the Medilog email link
/// is opened (Q-11, Q-12 addendum).
/// </para>
/// </remarks>
public sealed class AuthService : IAuthService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAccessTokenIssuer _accessTokenIssuer;
    private readonly AuthTokenService _authTokenService;
    private readonly TimeProvider _clock;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<VerifyEmailRequest> _verifyEmailValidator;
    private readonly IValidator<ResendVerificationRequest> _resendVerificationValidator;
    private readonly IValidator<ForgotPasswordRequest> _forgotPasswordValidator;
    private readonly IValidator<ResetPasswordRequest> _resetPasswordValidator;
    private readonly IValidator<GoogleSignInRequest> _googleSignInValidator;
    private readonly IValidator<GoogleRegistrationRequest> _googleRegistrationValidator;
    private readonly IGoogleTokenValidator _googleTokenValidator;

    public AuthService(
        IApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        IAccessTokenIssuer accessTokenIssuer,
        AuthTokenService authTokenService,
        TimeProvider clock,
        IGoogleTokenValidator googleTokenValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<RegisterRequest> registerValidator,
        IValidator<VerifyEmailRequest> verifyEmailValidator,
        IValidator<ResendVerificationRequest> resendVerificationValidator,
        IValidator<ForgotPasswordRequest> forgotPasswordValidator,
        IValidator<ResetPasswordRequest> resetPasswordValidator,
        IValidator<GoogleSignInRequest> googleSignInValidator,
        IValidator<GoogleRegistrationRequest> googleRegistrationValidator)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _accessTokenIssuer = accessTokenIssuer;
        _authTokenService = authTokenService;
        _clock = clock;
        _googleTokenValidator = googleTokenValidator;
        _loginValidator = loginValidator;
        _registerValidator = registerValidator;
        _verifyEmailValidator = verifyEmailValidator;
        _resendVerificationValidator = resendVerificationValidator;
        _forgotPasswordValidator = forgotPasswordValidator;
        _resetPasswordValidator = resetPasswordValidator;
        _googleSignInValidator = googleSignInValidator;
        _googleRegistrationValidator = googleRegistrationValidator;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_loginValidator, request, cancellationToken);

        var email = AuthRules.NormalizeEmail(request.Email);
        var account = await AuthRules.FindAccountAsync(_dbContext, email, cancellationToken);

        if (account is null)
        {
            // Same work as a real verification, so a missing email is not detectable by timing.
            _passwordHasher.Verify(request.Password, AuthRules.TimingEqualizationHash);

            throw new AuthenticationFailedException(AuthRules.InvalidCredentialsMessage);
        }

        if (!_passwordHasher.Verify(request.Password, account.PasswordHash))
        {
            throw new AuthenticationFailedException(AuthRules.InvalidCredentialsMessage);
        }

        AuthRules.EnsureCanSignIn(account);

        return CreateSession(account);
    }

    public async Task<AuthUserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_registerValidator, request, cancellationToken);

        var email = AuthRules.NormalizeEmail(request.Email);

        if (await AuthRules.FindAccountAsync(_dbContext, email, cancellationToken) is not null)
        {
            throw new ConflictException(
                AuthRules.EmailAlreadyRegisteredMessage,
                ErrorCodes.AuthEmailAlreadyRegistered);
        }

        var fullName = request.FullName.Trim();
        var account = AddRegistrationAccount(
            fullName,
            email,
            _passwordHasher.Hash(request.Password),
            NormalizeOptional(request.Phone),
            request.Role,
            NormalizeOptional(request.Specialization),
            AccountStatus.Inactive,
            emailVerifiedAtUtc: null);

        await _dbContext.SaveChangesAsync(cancellationToken);

        // The account exists now, so a failure to send the email does not lose it: the user can
        // request another link through resend-verification.
        await _authTokenService.IssueEmailVerificationAsync(
            account.Id,
            account.UserType,
            account.FullName,
            account.Email,
            cancellationToken);

        return ToUserResponse(account);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_verifyEmailValidator, request, cancellationToken);

        var token = await _authTokenService.RequireValidTokenAsync(
            request.Token,
            AuthTokenPurpose.EmailVerification,
            cancellationToken);

        var now = _clock.GetUtcNow();

        var accountExists = await AuthRules.MarkEmailVerifiedAsync(
            _dbContext,
            token.UserId,
            token.UserType,
            now,
            cancellationToken);

        if (!accountExists)
        {
            // The account was removed after the link was sent; treat the token as invalid rather
            // than confirming a token that protects nothing.
            throw new AuthenticationFailedException(
                AuthRules.InvalidTokenMessage,
                ErrorCodes.AuthTokenInvalid);
        }

        token.ConsumedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResendVerificationAsync(
        ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_resendVerificationValidator, request, cancellationToken);

        var email = AuthRules.NormalizeEmail(request.Email);
        var account = await AuthRules.FindAccountAsync(_dbContext, email, cancellationToken);

        // Unknown address, already verified, or an administrator-created account: nothing to send.
        // The caller always receives the same answer (AGENTS.md §5).
        if (account is null || account.IsEmailVerified)
        {
            return;
        }

        await _authTokenService.IssueEmailVerificationAsync(
            account.Id,
            account.UserType,
            account.FullName,
            account.Email,
            cancellationToken);
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_forgotPasswordValidator, request, cancellationToken);

        var email = AuthRules.NormalizeEmail(request.Email);
        var account = await AuthRules.FindAccountAsync(_dbContext, email, cancellationToken);

        // An unknown address is not an error and produces no email, so the response is identical
        // for registered and unregistered emails (AGENTS.md §5).
        if (account is null)
        {
            return;
        }

        // The mail goes to the address on the account, never to a caller-supplied one.
        await _authTokenService.IssuePasswordResetAsync(
            account.Id,
            account.UserType,
            account.FullName,
            account.Email,
            cancellationToken);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_resetPasswordValidator, request, cancellationToken);

        var token = await _authTokenService.RequireValidTokenAsync(
            request.Token,
            AuthTokenPurpose.PasswordReset,
            cancellationToken);

        var now = _clock.GetUtcNow();

        // Only the hash is stored; the new password never leaves this method (D-34).
        var passwordHash = _passwordHasher.Hash(request.NewPassword);

        var accountExists = await AuthRules.SetPasswordHashAsync(
            _dbContext,
            token.UserId,
            token.UserType,
            passwordHash,
            cancellationToken);

        if (!accountExists)
        {
            // The account was removed after the link was sent; the token protects nothing now.
            throw new AuthenticationFailedException(
                AuthRules.InvalidTokenMessage,
                ErrorCodes.AuthTokenInvalid);
        }

        token.ConsumedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthResponse> SignInWithGoogleAsync(
        GoogleSignInRequest request,
        CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_googleSignInValidator, request, cancellationToken);

        var identity = await ValidateGoogleIdentityAsync(request.IdToken, cancellationToken);

        var email = AuthRules.NormalizeEmail(identity.Email);
        var account = await AuthRules.FindAccountAsync(_dbContext, email, cancellationToken);

        if (account is null)
        {
            // No auto-creation: registration is the only way to get an account (Q-12).
            throw new AuthenticationFailedException(
                "Google sign-in is not available for this account.",
                ErrorCodes.AuthInvalidGoogleToken);
        }

        AuthRules.EnsureCanSignIn(account);

        return CreateSession(account);
    }

    public async Task<GoogleRegistrationResult> RegisterWithGoogleAsync(
        GoogleRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        await RequestValidation.ValidateAsync(_googleRegistrationValidator, request, cancellationToken);

        var identity = await ValidateGoogleIdentityAsync(request.IdToken, cancellationToken);
        var email = AuthRules.NormalizeEmail(identity.Email);
        var existingAccount = await AuthRules.FindAccountAsync(_dbContext, email, cancellationToken);

        if (existingAccount is not null)
        {
            AuthRules.EnsureCanSignIn(existingAccount);

            var session = CreateSession(existingAccount);

            return new GoogleRegistrationResult(
                Created: false,
                EmailVerificationRequired: false,
                User: session.User,
                Session: session);
        }

        var fullName = request.FullName.Trim();
        var specialization = NormalizeOptional(request.Specialization);
        // The entity requires a password hash even for accounts that authenticate with Google.
        var generatedPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var account = AddRegistrationAccount(
            fullName,
            email,
            _passwordHasher.Hash(generatedPassword),
            phone: null,
            request.Role,
            specialization,
            AccountStatus.Inactive,
            emailVerifiedAtUtc: null);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _authTokenService.IssueEmailVerificationAsync(
            account.Id,
            account.UserType,
            account.FullName,
            account.Email,
            cancellationToken);

        return new GoogleRegistrationResult(
            Created: true,
            EmailVerificationRequired: true,
            User: ToUserResponse(account),
            Session: null);
    }

    private async Task<GoogleTokenIdentity> ValidateGoogleIdentityAsync(
        string idToken,
        CancellationToken cancellationToken)
    {
        // Signature, issuer, audience and expiry are checked by the server-side validator.
        var identity = await _googleTokenValidator.ValidateAsync(idToken, cancellationToken);

        if (!identity.EmailVerified)
        {
            throw new AuthenticationFailedException(
                "Google sign-in is not available for this account.",
                ErrorCodes.AuthInvalidGoogleToken);
        }

        return identity;
    }

    private AuthAccount AddRegistrationAccount(
        string fullName,
        string email,
        string passwordHash,
        string? phone,
        UserRole role,
        string? specialization,
        AccountStatus accountStatus,
        DateTimeOffset? emailVerifiedAtUtc)
    {
        if (role == UserRole.Doctor && string.IsNullOrWhiteSpace(specialization))
        {
            throw new RequestValidationException(
                nameof(RegisterRequest.Specialization),
                "A specialization is required for a doctor.",
                "NotEmptyValidator");
        }

        if (role == UserRole.Secretary && !string.IsNullOrWhiteSpace(specialization))
        {
            throw new RequestValidationException(
                nameof(RegisterRequest.Specialization),
                "A specialization can only be given for a doctor.",
                "PredicateValidator");
        }

        if (role == UserRole.Doctor)
        {
            var doctor = new Doctor
            {
                FullName = fullName,
                Email = email,
                PasswordHash = passwordHash,
                Phone = phone,
                Specialization = specialization,
                AccountStatus = accountStatus,
                EmailVerifiedAtUtc = emailVerifiedAtUtc,
            };

            _dbContext.Doctors.Add(doctor);

            return new AuthAccount(
                doctor.Id,
                UserRole.Doctor,
                doctor.FullName,
                doctor.Email,
                doctor.PasswordHash,
                doctor.AccountStatus,
                doctor.EmailVerifiedAtUtc,
                doctor.Specialization);
        }

        if (role == UserRole.Secretary)
        {
            var secretary = new Secretary
            {
                FullName = fullName,
                Email = email,
                PasswordHash = passwordHash,
                Phone = phone,
                AccountStatus = accountStatus,
                EmailVerifiedAtUtc = emailVerifiedAtUtc,
            };

            _dbContext.Secretaries.Add(secretary);

            return new AuthAccount(
                secretary.Id,
                UserRole.Secretary,
                secretary.FullName,
                secretary.Email,
                secretary.PasswordHash,
                secretary.AccountStatus,
                secretary.EmailVerifiedAtUtc);
        }

        throw new RequestValidationException(
            nameof(RegisterRequest.Role),
            "Only Doctor or Secretary accounts can be registered.",
            "PredicateValidator");
    }

    private static AuthUserResponse ToUserResponse(AuthAccount account) =>
        new(
            account.Id,
            account.FullName,
            account.Email,
            account.Role,
            account.DoctorId,
            account.Specialization);

    /// <summary>
    /// Issues the access token and account summary for an account that passed every check.
    /// </summary>
    private AuthResponse CreateSession(AuthAccount account)
    {
        var token = _accessTokenIssuer.IssueAccessToken(account.Id, account.Role, account.DoctorId);

        return new AuthResponse(
            token.Token,
            token.ExpiresAtUtc,
            new AuthUserResponse(account.Id, account.FullName, account.Email, account.Role, account.DoctorId, account.Specialization));
    }

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
