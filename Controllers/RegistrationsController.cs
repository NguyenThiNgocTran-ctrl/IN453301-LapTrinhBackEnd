using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api")]
public class RegistrationsController : ControllerBase
{
    private readonly IRegistrationService _registrations;
    public RegistrationsController(IRegistrationService registrations) => _registrations = registrations;

    [HttpGet("courses/{courseId:int}/registrations")]
    [ProducesResponseType(typeof(IReadOnlyList<RegistrationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCourse(int courseId, [FromQuery] RegistrationStatus? status)
    {
        var result = await _registrations.GetByCourseAsync(courseId, status);
        return this.ToActionResult(result, list => Ok(list));
    }

    [HttpPost("courses/{courseId:int}/registrations")]
    [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(int courseId, CreateRegistrationRequest request)
    {
        var result = await _registrations.RegisterAsync(courseId, request.MemberId);
        return this.ToActionResult(result, dto => Created($"/api/registrations/{dto.Id}", dto));
    }

    [HttpPatch("registrations/{id:int}")]
    [ProducesResponseType(typeof(RegistrationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeStatus(int id, UpdateRegistrationStatusRequest request)
    {
        var result = await _registrations.ChangeStatusAsync(id, request.Status!.Value);
        return this.ToActionResult(result, dto => Ok(dto));
    }
}