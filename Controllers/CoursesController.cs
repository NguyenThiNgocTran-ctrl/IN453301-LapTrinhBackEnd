using System.ComponentModel.DataAnnotations;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Authorization;
using EduHub.Api.Caching;
using EduHub.Api.Security;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courses;
    private readonly IOutputCacheStore _outputCache;

    public CoursesController(ICourseService courses, IOutputCacheStore outputCache)
    {
        _courses = courses;
        _outputCache = outputCache;
    }

    /// <summary>Id and title of every course. Cached on the server (Output Cache, tag "courses") and by the browser (Cache-Control).</summary>
    [OutputCache(PolicyName = CachePolicies.Catalog)]
    [ResponseCache(Duration = 30, Location = ResponseCacheLocation.Any)]
    [HttpGet("catalog")]
    [ProducesResponseType<IReadOnlyList<CatalogItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogItemDto>>> Catalog()
        => Ok(await _courses.GetCatalogAsync());

    /// <summary>List courses (search by title, paged) with the number of active registrations.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CourseDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<CourseDetailDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery, Range(1, 10_000)] int page = 1,
        [FromQuery, Range(1, 100)] int size = 10)
        => Ok(await _courses.GetAllAsync(search, page, size));

    [HttpGet("{id:int}")]
    [ProducesResponseType<CourseDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDetailDto>> GetById(int id)
    {
        var dto = await _courses.GetAsync(id);
        return dto is null
            ? Problem(title: "Not Found", detail: $"Course {id} does not exist.", statusCode: StatusCodes.Status404NotFound)
            : Ok(dto);
    }

    // TODO(ch3b-T6): [Authorize(Policy = AuthPolicies.AdminOnly)] (401 without a token, 403 for a Member).
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [HttpPost]
    [ProducesResponseType<CourseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCourseRequest request, CancellationToken ct)
    {
        var result = await _courses.CreateAsync(request);
        var response = this.ToActionResult(result,
            dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
        if (response is ObjectResult { StatusCode: >= 200 and < 300 })
            await _outputCache.EvictByTagAsync(CachePolicies.CoursesTag, ct);
        return response;
    }

    // TODO(ch3b-T6): [Authorize(Policy = AuthPolicies.AdminOnly)].
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [HttpPut("{id:int}")]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateCourseRequest request, CancellationToken ct)
    {
        var response = this.ToActionResult(await _courses.UpdateAsync(id, request), dto => Ok(dto));
        if (response is ObjectResult { StatusCode: >= 200 and < 300 })
            await _outputCache.EvictByTagAsync(CachePolicies.CoursesTag, ct);
        return response;
    }

    // TODO(ch3b-T6): [Authorize(Policy = AuthPolicies.CanDeleteCourses)] (the token must carry Permission = courses.delete).
    [Authorize(Policy = AuthPolicies.CanDeleteCourses)]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var response = this.ToActionResult(await _courses.DeleteAsync(id), _ => NoContent());
        if (response is StatusCodeResult { StatusCode: >= 200 and < 300 })
            await _outputCache.EvictByTagAsync(CachePolicies.CoursesTag, ct);
        return response;
    }
}