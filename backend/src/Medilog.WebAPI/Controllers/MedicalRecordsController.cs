using Medilog.Application.Common.Paging;
using Medilog.Application.Common.Security;
using Medilog.Application.Features.MedicalRecords;
using Medilog.Application.Features.MedicalRecords.Requests;
using Medilog.Application.Features.MedicalRecords.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medilog.WebAPI.Controllers;

/// <summary>
/// HTTP surface for reading a patient's medical profile, paged medical history
/// (F3-C2) and the patient medical timeline (F10-C1).
/// </summary>
/// <remarks>
/// Every action is a thin adapter over <see cref="IMedicalRecordService"/>: no validation, query
/// or ownership rule lives here (AGENTS.md §4.1, §4.4). The acting doctor is resolved from the
/// authenticated principal inside the service (D-11); a non-doctor principal is rejected there
/// with <c>403 medical.access_denied</c> before any data access, and a patient outside the
/// acting doctor's workspace reports the same <c>404 patient.not_found</c> as an unknown one.
/// Routes are patient-centric (F3-C2 P-1) and do not touch the visit-centric F4 routes under
/// <c>api/medical-visits</c>.
/// </remarks>
[ApiController]
[Route("api/patients/{patientId:guid}")]
[Authorize(Roles = Roles.Doctor)]
public sealed class MedicalRecordsController : ControllerBase
{
    private readonly IMedicalRecordService _medicalRecords;

    public MedicalRecordsController(IMedicalRecordService medicalRecords)
    {
        _medicalRecords = medicalRecords;
    }

    /// <summary>Returns the medical profile of one of the acting doctor's own patients.</summary>
    [HttpGet("medical-profile")]
    [ProducesResponseType(typeof(PatientMedicalProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PatientMedicalProfileResponse>> GetMedicalProfileAsync(
        Guid patientId,
        CancellationToken cancellationToken)
    {
        var response = await _medicalRecords.GetMedicalProfileAsync(
            new GetMedicalProfileRequest(patientId),
            cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// Returns one page of the patient's previous visits with their linked clinical records,
    /// newest first. Paging follows the shared Q-04 contract: <c>pageNumber</c> (default 1) and
    /// <c>pageSize</c> (default 10, maximum 50), validated by the service.
    /// </summary>
    /// <remarks>
    /// The paging values bind as scalars (instead of model-binding the whole request record)
    /// because the patient id arrives in the route, not the query string; the shared defaults
    /// still come only from <see cref="PagingDefaults"/>.
    /// </remarks>
    [HttpGet("medical-visits")]
    [ProducesResponseType(typeof(PagedResult<MedicalVisitResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<MedicalVisitResponse>>> ListMedicalVisitsAsync(
        Guid patientId,
        [FromQuery(Name = "pageNumber")] int pageNumber = PagingDefaults.DefaultPageNumber,
        [FromQuery(Name = "pageSize")] int pageSize = PagingDefaults.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var response = await _medicalRecords.GetMedicalHistoryAsync(
            new GetMedicalHistoryRequest(patientId, pageNumber, pageSize),
            cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// Returns one page of the patient's medical timeline (F10-C1): visits,
    /// diagnoses, medications and clinical notes in one chronological feed,
    /// newest first. Optional filters: <c>eventType</c> (one of Visit,
    /// Diagnosis, Medication, MedicalNote — case-insensitive) and the
    /// <c>from</c>/<c>to</c> instant window. Paging follows the shared Q-04
    /// contract: <c>pageNumber</c> (default 1) and <c>pageSize</c> (default 10,
    /// maximum 50), validated by the service.
    /// </summary>
    /// <remarks>
    /// The scalar-binding convention from <c>medical-visits</c> applies: the
    /// patient id arrives in the route, so every filter binds as a scalar from
    /// the query string. The diagnosis source has no time-of-day, so the
    /// <c>from</c>/<c>to</c> window applies to it in UTC calendar days.
    /// </remarks>
    [HttpGet("timeline")]
    [ProducesResponseType(typeof(PagedResult<PatientTimelineEventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<PatientTimelineEventResponse>>> GetPatientTimelineAsync(
        Guid patientId,
        [FromQuery(Name = "eventType")] string? eventType = null,
        [FromQuery(Name = "from")] DateTimeOffset? from = null,
        [FromQuery(Name = "to")] DateTimeOffset? to = null,
        [FromQuery(Name = "pageNumber")] int pageNumber = PagingDefaults.DefaultPageNumber,
        [FromQuery(Name = "pageSize")] int pageSize = PagingDefaults.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var response = await _medicalRecords.GetPatientTimelineAsync(
            new GetPatientTimelineRequest(patientId, eventType, from, to, pageNumber, pageSize),
            cancellationToken);

        return Ok(response);
    }
}
