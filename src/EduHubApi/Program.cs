using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? Environment.GetEnvironmentVariable("EDUHUB_CONNECTION_STRING")
    ?? throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối PostgreSQL (DefaultConnection hoặc EDUHUB_CONNECTION_STRING).");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

// Endpoint kiểm tra hoạt động cơ bản
app.MapGet("/", () => Results.Ok(new { message = "EduHub Mini API is running!" }));

// ================= ENDPOINTS THEO THIẾT KẾ MỤC 2.1 & 3.2 (/api/v1) =================

// A. GET /api/v1/courses/{courseId}/registrations - Xem danh sách đăng ký của một khóa học
app.MapGet("/api/v1/courses/{courseId:int}/registrations", async (NpgsqlDataSource db, int courseId) =>
{
    await using var checkCmd = db.CreateCommand("SELECT 1 FROM courses WHERE id = @courseId;");
    checkCmd.Parameters.AddWithValue("courseId", courseId);
    if (await checkCmd.ExecuteScalarAsync() is null)
        return Results.NotFound(new { error = $"Không tìm thấy khóa học với id = {courseId}." });

    var sql = """
        SELECT r.id, r.member_id, m.full_name, m.email, r.course_id, r.status
        FROM registrations r
        JOIN members m ON r.member_id = m.id
        WHERE r.course_id = @courseId
        ORDER BY r.id;
        """;

    await using var cmd = db.CreateCommand(sql);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var list = new List<object>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new
        {
            id = reader.GetInt32(0),
            memberId = reader.GetInt32(1),
            memberName = reader.GetString(2),
            memberEmail = reader.GetString(3),
            courseId = reader.GetInt32(4),
            status = reader.GetString(5)
        });
    }
    return Results.Ok(list);
});

// B. POST /api/v1/courses/{courseId}/registrations - Tạo đăng ký mới (trả về Problem Details 409 khi trùng)
app.MapPost("/api/v1/courses/{courseId:int}/registrations", async (NpgsqlDataSource db, int courseId, CreateV1RegistrationDto dto) =>
{
    await using var courseCmd = db.CreateCommand("SELECT capacity FROM courses WHERE id = @courseId;");
    courseCmd.Parameters.AddWithValue("courseId", courseId);
    var capObj = await courseCmd.ExecuteScalarAsync();
    if (capObj is null)
        return Results.NotFound(new { error = $"Không tìm thấy khóa học với id = {courseId}." });

    await using var memberCmd = db.CreateCommand("SELECT 1 FROM members WHERE id = @memberId;");
    memberCmd.Parameters.AddWithValue("memberId", dto.MemberId);
    if (await memberCmd.ExecuteScalarAsync() is null)
        return Results.NotFound(new { error = $"Không tìm thấy thành viên với id = {dto.MemberId}." });

    await using var countCmd = db.CreateCommand("SELECT COUNT(*) FROM registrations WHERE course_id = @courseId AND status <> 'cancelled';");
    countCmd.Parameters.AddWithValue("courseId", courseId);
    long currentCount = (long)(await countCmd.ExecuteScalarAsync() ?? 0L);
    if (currentCount >= (int)capObj)
        return Results.BadRequest(new { error = "Khóa học đã đủ sĩ số tối đa." });

    var insertSql = """
        INSERT INTO registrations (member_id, course_id, status)
        VALUES (@memberId, @courseId, 'pending')
        RETURNING id, member_id, course_id, status;
        """;

    try
    {
        await using var insertCmd = db.CreateCommand(insertSql);
        insertCmd.Parameters.AddWithValue("memberId", dto.MemberId);
        insertCmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await insertCmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        var created = new
        {
            id = reader.GetInt32(0),
            memberId = reader.GetInt32(1),
            courseId = reader.GetInt32(2),
            status = reader.GetString(3)
        };
        return Results.Created($"/api/v1/registrations/{created.id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == "23505")
    {
        return Results.Problem(
            type: "https://eduhub.example.com/probs/duplicate-registration",
            title: "Đăng ký bị trùng lặp",
            statusCode: StatusCodes.Status409Conflict,
            detail: $"Thành viên có mã {dto.MemberId} đã đăng ký khóa học có mã {courseId} trước đó."
        );
    }
});

// C. PATCH /api/v1/registrations/{id} - Xác nhận / cập nhật trạng thái đăng ký
app.MapPatch("/api/v1/registrations/{id:int}", async (NpgsqlDataSource db, int id, UpdateStatusDto dto) =>
{
    var status = dto.Status?.Trim().ToLower();
    if (status is not ("pending" or "confirmed" or "cancelled"))
        return Results.BadRequest(new { error = "Trạng thái (status) phải là 'pending', 'confirmed' hoặc 'cancelled'." });

    var sql = """
        UPDATE registrations
        SET status = @status
        WHERE id = @id
        RETURNING id, member_id, course_id, status;
        """;

    await using var cmd = db.CreateCommand(sql);
    cmd.Parameters.AddWithValue("id", id);
    cmd.Parameters.AddWithValue("status", status);

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
        return Results.NotFound(new { error = $"Không tìm thấy phiếu đăng ký id = {id}." });

    return Results.Ok(new
    {
        id = reader.GetInt32(0),
        memberId = reader.GetInt32(1),
        courseId = reader.GetInt32(2),
        status = reader.GetString(3)
    });
});

// D. DELETE /api/v1/registrations/{id} - Hủy phiếu đăng ký
app.MapDelete("/api/v1/registrations/{id:int}", async (NpgsqlDataSource db, int id) =>
{
    await using var cmd = db.CreateCommand("DELETE FROM registrations WHERE id = @id;");
    cmd.Parameters.AddWithValue("id", id);
    var rows = await cmd.ExecuteNonQueryAsync();
    return rows == 0
        ? Results.NotFound(new { error = $"Không tìm thấy phiếu đăng ký id = {id}." })
        : Results.NoContent();
});

// ================= CÁC ENDPOINT MỞ RỘNG QUẢN LÝ KHÓA HỌC & THÀNH VIÊN =================

app.MapGet("/api/courses", async (NpgsqlDataSource db, string? q) =>
{
    var hasQuery = !string.IsNullOrWhiteSpace(q);
    var sql = hasQuery
        ? """
          SELECT c.id, c.title, c.capacity,
                 COUNT(r.id) FILTER (WHERE r.status <> 'cancelled') AS enrolled_count
          FROM courses c
          LEFT JOIN registrations r ON c.id = r.course_id
          WHERE c.title ILIKE '%' || @q || '%'
          GROUP BY c.id
          ORDER BY c.id;
          """
        : """
          SELECT c.id, c.title, c.capacity,
                 COUNT(r.id) FILTER (WHERE r.status <> 'cancelled') AS enrolled_count
          FROM courses c
          LEFT JOIN registrations r ON c.id = r.course_id
          GROUP BY c.id
          ORDER BY c.id;
          """;

    await using var cmd = db.CreateCommand(sql);
    if (hasQuery)
        cmd.Parameters.AddWithValue("q", q!.Trim());

    var courses = new List<object>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        courses.Add(new
        {
            id = reader.GetInt32(0),
            title = reader.GetString(1),
            capacity = reader.GetInt32(2),
            enrolledCount = reader.GetInt64(3)
        });
    }
    return Results.Ok(courses);
});

app.MapGet("/api/members", async (NpgsqlDataSource db) =>
{
    await using var cmd = db.CreateCommand("SELECT id, full_name, email FROM members ORDER BY id;");
    var members = new List<object>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        members.Add(new
        {
            id = reader.GetInt32(0),
            fullName = reader.GetString(1),
            email = reader.GetString(2)
        });
    }
    return Results.Ok(members);
});

app.Run();

record CreateV1RegistrationDto(int MemberId);
record UpdateStatusDto(string Status);