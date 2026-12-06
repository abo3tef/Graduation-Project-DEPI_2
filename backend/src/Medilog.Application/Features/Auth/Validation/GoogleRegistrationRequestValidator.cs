using FluentValidation;
using Medilog.Application.Common;
using Medilog.Application.Features.Auth.Contracts;

namespace Medilog.Application.Features.Auth.Validation;

/// <summary>Validates Google registration input before the token and account are processed.</summary>
public sealed class GoogleRegistrationRequestValidator : AbstractValidator<GoogleRegistrationRequest>
{
    private const int NameMaxLength = 200;
    private const int SpecializationMaxLength = 150;

    public GoogleRegistrationRequestValidator()
    {
        RuleFor(request => request.IdToken)
            .NotEmpty()
            .WithMessage("A Google ID token is required.")
            .MaximumLength(8192)
            .WithMessage("The Google ID token is not valid.");

        RuleFor(request => request.FullName)
            .Must(fullName => !string.IsNullOrWhiteSpace(fullName))
            .WithMessage("A full name is required.")
            .MaximumLength(NameMaxLength)
            .WithMessage("The full name is too long.");

        RuleFor(request => request.Role)
            .Must(role => role is UserRole.Doctor or UserRole.Secretary)
            .WithMessage("Only Doctor or Secretary accounts can be registered.");

        RuleFor(request => request.Specialization)
            .MaximumLength(SpecializationMaxLength)
            .WithMessage("The specialization is too long.")
            .When(request => !string.IsNullOrWhiteSpace(request.Specialization));

        RuleFor(request => request.Specialization)
            .Must(specialization => !string.IsNullOrWhiteSpace(specialization))
            .WithMessage("A specialization is required for a doctor.")
            .When(request => request.Role == UserRole.Doctor);

        RuleFor(request => request.Specialization)
            .Must(string.IsNullOrWhiteSpace)
            .WithMessage("A specialization can only be given for a doctor.")
            .When(request => request.Role == UserRole.Secretary);
    }
}
