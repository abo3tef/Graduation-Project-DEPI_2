using Medilog.Application.Common;
using Medilog.Application.Common.Abstractions;
using Medilog.Application.Common.Exceptions;
using Medilog.Application.Features.Auth.Contracts;
using Medilog.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Medilog.Application.Tests.Auth;

/// <summary>Google registration creates a verified account or reuses the matching active account.</summary>
public sealed class GoogleRegistrationTests
{
    private const string GoogleToken = "firebase-id-token";

    [Fact]
    public async Task New_verified_google_doctor_is_created_active_and_signed_in()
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
        Assert.Equal(UserRole.Doctor, result.Session.User.Role);
        Assert.Equal(result.Session.User.Id, result.Session.User.DoctorId);

        var doctor = await fixture.DbContext.Doctors.SingleAsync();
        Assert.Equal("doctor@medilog.test", doctor.Email);
        Assert.Equal("Dr Google", doctor.FullName);
        Assert.Equal("Cardiology", doctor.Specialization);
        Assert.Equal(AccountStatus.Active, doctor.AccountStatus);
        Assert.Equal(fixture.Clock.GetUtcNow(), doctor.EmailVerifiedAtUtc);
        Assert.NotEmpty(doctor.PasswordHash);
        Assert.Empty(fixture.Email.Messages);
    }

    [Fact]
    public async Task New_verified_google_secretary_is_created_without_a_specialization()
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
        Assert.Equal(UserRole.Secretary, result.Session.User.Role);
        Assert.Null(result.Session.User.DoctorId);

        var secretary = await fixture.DbContext.Secretaries.SingleAsync();
        Assert.Equal("secretary@medilog.test", secretary.Email);
        Assert.Equal(AccountStatus.Active, secretary.AccountStatus);
        Assert.Equal(fixture.Clock.GetUtcNow(), secretary.EmailVerifiedAtUtc);
        Assert.Empty(fixture.DbContext.Doctors);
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
        Assert.Equal(secretary.Id, result.Session.User.Id);
        Assert.Equal(UserRole.Secretary, result.Session.User.Role);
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
