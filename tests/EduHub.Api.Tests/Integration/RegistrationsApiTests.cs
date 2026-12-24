using System.Net;
using System.Net.Http.Json;
using EduHub.Api.Domain;
using EduHub.Api.Dtos;
using EduHub.Api.Tests.Support;

namespace EduHub.Api.Tests.Integration;

public class RegistrationsApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;
    public RegistrationsApiTests(ApiFactory factory) => _client = factory.CreateClient();

    private async Task<int> NewCourseAsync(int capacity)
    {
        var response = await _client.PostJsonAsync("/api/courses",
            new { title = $"Course {Guid.NewGuid():N}", capacity, fee = 0 });
        return (await response.ReadAsync<CourseDto>()).Id;
    }

    private async Task<int> NewMemberAsync()
    {
        var response = await _client.PostJsonAsync("/api/members",
            new { fullName = "Member", email = $"m.{Guid.NewGuid():N}@dthu.edu.vn" });
        return (await response.ReadAsync<MemberDto>()).Id;
    }

    [Fact]
    public async Task Register_Returns201_WithPendingStatus()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var response = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.ReadAsync<RegistrationDto>();
        Assert.Equal(RegistrationStatus.Pending, dto.Status);
    }

    [Fact]
    public async Task Register_Twice_Returns409()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var first = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });
        var second = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_WhenCourseIsFull_Returns409()
    {
        var course = await NewCourseAsync(1);
        var m1 = await NewMemberAsync();
        var m2 = await NewMemberAsync();

        var first = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = m1 });
        var second = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = m2 });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_MissingCourseOrMember_Returns404()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();

        var missingCourse = await _client.PostJsonAsync("/api/courses/999999/registrations", new { memberId = member });
        var missingMember = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = 999999 });

        Assert.Equal(HttpStatusCode.NotFound, missingCourse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingMember.StatusCode);
    }

    [Fact]
    public async Task Register_MemberIdZero_Returns400()
    {
        var course = await NewCourseAsync(5);

        var response = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_ConfirmThenCancel_Returns200_ThenConfirmAgainReturns409()
    {
        var course = await NewCourseAsync(5);
        var member = await NewMemberAsync();
        var create = await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = member });
        var reg = await create.ReadAsync<RegistrationDto>();

        var confirm = await _client.PatchAsJsonAsync($"/api/registrations/{reg.Id}", new { status = "confirmed" });
        var cancel = await _client.PatchAsJsonAsync($"/api/registrations/{reg.Id}", new { status = "cancelled" });
        var confirmAgain = await _client.PatchAsJsonAsync($"/api/registrations/{reg.Id}", new { status = "confirmed" });

        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, confirmAgain.StatusCode);
    }

    [Fact]
    public async Task ListByCourse_FiltersByStatus()
    {
        var course = await NewCourseAsync(5);
        var m1 = await NewMemberAsync();
        var m2 = await NewMemberAsync();

        var r1 = await (await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = m1 })).ReadAsync<RegistrationDto>();
        await _client.PostJsonAsync($"/api/courses/{course}/registrations", new { memberId = m2 });
        await _client.PatchAsJsonAsync($"/api/registrations/{r1.Id}", new { status = "confirmed" });

        var list = await _client.GetAsync($"/api/courses/{course}/registrations?status=confirmed");

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var items = await list.ReadAsync<List<RegistrationDto>>();
        Assert.Single(items);
        Assert.Equal(r1.Id, items[0].Id);
        Assert.Equal(RegistrationStatus.Confirmed, items[0].Status);
    }
}