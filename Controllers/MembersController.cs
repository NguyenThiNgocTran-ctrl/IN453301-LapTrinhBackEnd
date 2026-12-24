using System.ComponentModel.DataAnnotations;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembersController : ControllerBase
{
    private readonly IMemberService _members;
    public MembersController(IMemberService members) => _members = members;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MemberDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<MemberDto>>> GetAll(
        [FromQuery, Range(1, 10_000)] int page = 1,
        [FromQuery, Range(1, 100)] int size = 10)
        => Ok(await _members.GetAllAsync(page, size));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MemberDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MemberDto>> GetById(int id)
    {
        var dto = await _members.GetAsync(id);
        return dto is null
            ? Problem(title: "Not Found", detail: $"Member {id} not found.", statusCode: StatusCodes.Status404NotFound)
            : Ok(dto);
    }

    [HttpPost]
    [ProducesResponseType(typeof(MemberDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateMemberRequest request)
    {
        var result = await _members.CreateAsync(request);
        return this.ToActionResult(result, dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto));
    }
}