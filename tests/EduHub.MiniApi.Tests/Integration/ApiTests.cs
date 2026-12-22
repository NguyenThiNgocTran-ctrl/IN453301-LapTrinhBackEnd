using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>3.2: integration tests through HTTP with ApiFactory (no real PostgreSQL or Redis).</summary>
public class ApiTests
{
    [Fact]
    public async Task GetCourses_LanDauMiss_LanSauHit_ChiQueryDbMotLan()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("MISS", first.Headers.GetValues("X-Cache").Single());
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal("HIT", second.Headers.GetValues("X-Cache").Single());
        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task PostRegistration_ThanhCong_XoaCache_GetSauLaMiss()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var firstGet = await client.GetAsync("/api/v1/courses");
        Assert.Equal("MISS", firstGet.Headers.GetValues("X-Cache").Single());

        var post = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 5 });
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var secondGet = await client.GetAsync("/api/v1/courses");
        Assert.Equal("MISS", secondGet.Headers.GetValues("X-Cache").Single());
        Assert.Equal(2, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task Cors_Preflight_ChiChoPhepOrigin5173()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var allowedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/courses");
        allowedReq.Headers.Add("Origin", "http://localhost:5173");
        allowedReq.Headers.Add("Access-Control-Request-Method", "GET");
        var allowedRes = await client.SendAsync(allowedReq);

        Assert.True(allowedRes.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedOrigin));
        Assert.Equal("http://localhost:5173", allowedOrigin.Single());

        using var deniedReq = new HttpRequestMessage(HttpMethod.Options, "/api/v1/courses");
        deniedReq.Headers.Add("Origin", "http://evil.example.com");
        deniedReq.Headers.Add("Access-Control-Request-Method", "GET");
        var deniedRes = await client.SendAsync(deniedReq);

        Assert.False(deniedRes.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PostRegistration_VuotRateLimit_Tra429ProblemDetails()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        HttpResponseMessage? lastResponse = null;
        for (var i = 0; i < 6; i++)
        {
            lastResponse = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 5 });
        }

        Assert.NotNull(lastResponse);
        Assert.Equal(HttpStatusCode.TooManyRequests, lastResponse.StatusCode);
        Assert.Equal("application/problem+json", lastResponse.Content.Headers.ContentType?.MediaType);
    }
}