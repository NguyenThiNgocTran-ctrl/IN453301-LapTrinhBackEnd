
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// GET /api/v1/courses/{courseId}/registrations
app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (int courseId, NpgsqlDataSource db, CancellationToken ct) =>
{
    await using var checkCmd = db.CreateCommand("SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId)");
    checkCmd.Parameters.AddWithValue("courseId", courseId);
    var courseExists = (bool)(await checkCmd.ExecuteScalarAsync(ct))!;
    if (!courseExists)
        return Results.Problem(
            title: "Not Found",
            detail: $"Course {courseId} does not exist.",
            statusCode: StatusCodes.Status404NotFound,
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

    await using var cmd = db.CreateCommand("""
        SELECT r.id, r.member_id, m.full_name, r.course_id, r.status
        FROM registrations r
        JOIN members m ON m.id = r.member_id
        WHERE r.course_id = @courseId
        ORDER BY r.id
        """);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var list = new List<RegistrationListItem>();
    await using var reader = await cmd.ExecuteReaderAsync(ct);
    while (await reader.ReadAsync(ct))
    {
        list.Add(new RegistrationListItem(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetInt32(3),
            reader.GetString(4)));
    }

    return Results.Ok(list);
});

// POST /api/v1/courses/{courseId}/registrations
app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (
    int courseId, CreateRegistrationRequest body, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (body.MemberId <= 0)
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["memberId"] = ["memberId must be a positive integer."],
        });

    await using var courseCmd = db.CreateCommand("SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId)");
    courseCmd.Parameters.AddWithValue("courseId", courseId);
    if (!(bool)(await courseCmd.ExecuteScalarAsync(ct))!)
        return Results.Problem(
            title: "Not Found",
            detail: $"Course {courseId} does not exist.",
            statusCode: StatusCodes.Status404NotFound,
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

    await using var memberCmd = db.CreateCommand("SELECT EXISTS (SELECT 1 FROM members WHERE id = @memberId)");
    memberCmd.Parameters.AddWithValue("memberId", body.MemberId);
    if (!(bool)(await memberCmd.ExecuteScalarAsync(ct))!)
        return Results.Problem(
            title: "Not Found",
            detail: $"Member {body.MemberId} does not exist.",
            statusCode: StatusCodes.Status404NotFound,
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

    await using var cmd = db.CreateCommand("""
        INSERT INTO registrations (member_id, course_id)
        VALUES (@memberId, @courseId)
        RETURNING id, status
        """);
    cmd.Parameters.AddWithValue("memberId", body.MemberId);
    cmd.Parameters.AddWithValue("courseId", courseId);

    try
    {
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        var created = new RegistrationDto(reader.GetInt32(0), body.MemberId, courseId, reader.GetString(1));
        return Results.Created($"/api/v1/registrations/{created.Id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return Results.Problem(
            title: "Duplicate registration",
            detail: $"Member {body.MemberId} has already registered for course {courseId}.",
            statusCode: StatusCodes.Status409Conflict,
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");
    }
});

// PATCH /api/v1/registrations/{id}
app.MapPatch("/api/v1/registrations/{id:int}", async (
    int id, UpdateStatusRequest body, NpgsqlDataSource db, CancellationToken ct) =>
{
    if (body.Status is not ("confirmed" or "cancelled"))
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["status"] = ["status must be 'confirmed' or 'cancelled'."],
        });

    await using var getCmd = db.CreateCommand(
        "SELECT id, member_id, course_id, status FROM registrations WHERE id = @id");
    getCmd.Parameters.AddWithValue("id", id);

    RegistrationDto? current = null;
    await using (var reader = await getCmd.ExecuteReaderAsync(ct))
    {
        if (await reader.ReadAsync(ct))
            current = new RegistrationDto(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetString(3));
    }

    if (current is null)
        return Results.Problem(
            title: "Not Found",
            detail: $"Registration {id} does not exist.",
            statusCode: StatusCodes.Status404NotFound,
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

    var allowed = (current.Status, body.Status) switch
    {
        ("pending", "confirmed") => true,
        ("pending", "cancelled") => true,
        ("confirmed", "cancelled") => true,
        _ => false,
    };

    if (!allowed)
        return Results.Problem(
            title: "Invalid status change",
            detail: $"Registration {id} cannot change from '{current.Status}' to '{body.Status}'.",
            statusCode: StatusCodes.Status409Conflict,
            type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");

    await using var updateCmd = db.CreateCommand("UPDATE registrations SET status = @status WHERE id = @id");
    updateCmd.Parameters.AddWithValue("status", body.Status);
    updateCmd.Parameters.AddWithValue("id", id);
    await updateCmd.ExecuteNonQueryAsync(ct);

    return Results.Ok(current with { Status = body.Status });
});

app.Run();

public record RegistrationListItem(int Id, int MemberId, string FullName, int CourseId, string Status);
public record RegistrationDto(int Id, int MemberId, int CourseId, string Status);
public record CreateRegistrationRequest(int MemberId);
public record UpdateStatusRequest(string? Status);