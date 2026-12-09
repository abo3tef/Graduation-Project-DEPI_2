using AutoMapper;
using Medilog.Application.Features.Payments.Responses;
using Medilog.Domain.Entities;

namespace Medilog.Application.Features.Payments;

/// <summary>
/// AutoMapper profile for the payments feature. Only a read mapping is needed:
/// client input reaches the domain through the validated request and
/// <see cref="Payment.Create"/>, so identifiers, ownership, status and the paid
/// timestamp are never mapped from client input.
/// </summary>
public sealed class PaymentsMappingProfile : Profile
{
    public PaymentsMappingProfile()
    {
        CreateMap<Payment, PaymentResponse>()
            .ConstructUsing(source => new PaymentResponse(
                source.Id,
                source.PatientId,
                source.Patient.FullName,
                source.DoctorId,
                source.AppointmentId,
                source.Appointment.AppointmentDate,
                source.Amount,
                source.Method,
                source.Status,
                source.PaidAtUtc,
                source.Notes,
                source.StripeCheckoutState,
                source.StripeCheckoutExpiresAtUtc));
    }
}
