using Medilog.Application.Common;
using Medilog.Application.Common.Abstractions;
using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Auth.Contracts;
using Medilog.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Medilog.Application.Tests.Auth;

/// <summary>Google registration creates an email-pending account or reuses an eligible account.</summary>
public sealed class GoogleRegistrationTests
{
    private const string GoogleToken = "firebase-id-token";

    [Fact]
    public async Task New_verified_google_doctor_requires_medilog_email_verification()
    {
        // Arrange
        using var fixture = new AuthFixture();
        fixture.GoogleValidator.NextIdentity = new GoogleTokenIdentity(
            "google-subject",
            "Doctor@Medilog.Test",
            EmailVerified: true);

        // Act
        var result = await fixture.Service.RegisterWithGoogleAsync(
            new GoogleRegistrationRequest(
                GoogleToken,
                "Dr Google",
                UserRole.Doctor,
                "Cardiology"),
            CancellationToken.None);

        // Assert
        Assert.True(result.Created);
        Assert.True(result.EmailVerificationRequired);
        Assert.Null(result.Session);
        Assert.Equal(UserRole.Doctor, result.User.Role);
        Assert.Equal(result.User.Id, result.User.DoctorId);

        var doctor = await fixture.DbContext.Doctors.SingleAsync();
        Assert.Equal("doctor@medilog.test", doctor.Email);
        Assert.Equal("Dr Google", doctor.FullName);
        Assert.Equal("Cardiology", doctor.Specialization);
        Assert.Equal(AccountStatus.Inactive, doctor.AccountStatus);
        Assert.Null(doctor.EmailVerifiedAtUtc);
        Assert.NotEmpty(doctor.PasswordHash);
        Assert.Single(fixture.Email.Messages);
        Assert.Empty(fixture.TokenIssuer.Calls);
        var token = await fixture.DbContext.AuthTokens.SingleAsync();
        Assert.Equal(doctor.Id, token.UserId);
        Assert.Equal(UserType.Doctor, token.UserType);
        Assert.Equal(AuthTokenPurpose.EmailVerification, token.Purpose);
    }

    [Fact]
    public async Task New_verified_google_secretary_requires_medilog_email_verification()
    {
        // Arrange
        using var fixture = new AuthFixture();
        fixture.GoogleValidator.NextIdentity = new GoogleTokenIdentity(
            "google-subject",
            "secretary@medilog.test",
            EmailVerified: true);

        // Act
        var result = await fixture.Service.RegisterWithGoogleAsync(
            new GoogleRegistrationRequest(
                GoogleToken,
                "Google Secretary",
                UserRole.Secretary,
                null),
            CancellationToken.None);

        // Assert
        Assert.True(result.Created);
        Assert.True(result.EmailVerificationRequired);
        Assert.Null(result.Session);
        Assert.Equal(UserRole.Secretary, result.User.Role);
        Assert.Null(result.User.DoctorId);

        var secretary = await fixture.DbContext.Secretaries.SingleAsync();
        Assert.Equal("secretary@medilog.test", secretary.Email);
        Assert.Equal(AccountStatus.Inactive, secretary.AccountStatus);
        Assert.Null(secretary.EmailVerifiedAtUtc);
        Assert.Empty(fixture.DbContext.Doctors);
        Assert.Single(fixture.Email.Messages);
    }

    [Fact]
    public async Task Matching_existing_account_is_signed_in_without_changing_its_role_or_duplicating_it()
    {
        // Arrange
        using var fixture = new AuthFixture();
        var secretary = fixture.AddSecretary();
        fixture.GoogleValidator.NextIdentity = new GoogleTokenIdentity(
            "google-subject",
            secretary.Email,
            EmailVerified: true);

        // Act
        var result = await fixture.Service.RegisterWithGoogleAsync(
            new GoogleRegistrationRequest(
                GoogleToken,
                "Ignored New Name",
                UserRole.Doctor,
                "Cardiology"),
            CancellationToken.None);

        // Assert
        Assert.False(result.Created);
        Assert.False(result.EmailVerificationRequired);
        Assert.NotNull(result.Session);
        Assert.Equal(secretary.Id, result.User.Id);
        Assert.Equal(UserRole.Secretary, result.User.Role);
        Assert.Equal(secretary.Id, result.Session.User.Id);
        Assert.Empty(fixture.DbContext.Doctors);
        Assert.Single(fixture.DbContext.Secretaries);
    }

    [Fact]
    public async Task Existing_inactive_account_cannot_be_activated_by_google_registration()
    {
        // Arrange
        using var fixture = new AuthFixture();
        var doctor = fixture.AddDoctor(status: AccountStatus.Inactive);
        fixture.GoogleValidator.NextIdentity = new GoogleTokenIdentity(
            "google-subject",
            doctor.Email,
            EmailVerified: true);

        // Act
        var failure = await Assert.ThrowsAsync<ForbiddenException>(
            () => fixture.Service.RegisterWithGoogleAsync(
                new GoogleRegistrationRequest(
                    GoogleToken,
                    "Another Name",
                    UserRole.Doctor,
                    "Cardiology"),
                CancellationToken.None));

        // Assert
        Assert.Equal(ErrorCodes.AuthAccountInactive, failure.Code);
        Assert.Single(fixture.DbContext.Doctors);
        Assert.Empty(fixture.TokenIssuer.Calls);
    }
}
