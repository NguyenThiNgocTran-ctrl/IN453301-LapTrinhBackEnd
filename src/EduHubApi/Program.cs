using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=1234";

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

// Endpoint kiểm tra hoạt động cơ bản
app.MapGet("/", () => Results.Ok(new { message = "EduHub Mini API is running!" }));

// 1. GET /api/courses - Lấy danh sách khóa học (hỗ trợ tìm kiếm theo từ khóa ?q=)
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

// 2. GET /api/courses/{id} - Xem chi tiết 1 khóa học
app.MapGet("/api/courses/{id:int}", async (NpgsqlDataSource db, int id) =>
{
    var sql = """
        SELECT c.id, c.title, c.capacity,
               COUNT(r.id) FILTER (WHERE r.status <> 'cancelled') AS enrolled_count
        FROM courses c
        LEFT JOIN registrations r ON c.id = r.course_id
        WHERE c.id = @id
        GROUP BY c.id;
        """;

    await using var cmd = db.CreateCommand(sql);
    cmd.Parameters.AddWithValue("id", id);

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
        return Results.NotFound(new { error = $"Không tìm thấy khóa học với id = {id}" });

    return Results.Ok(new
    {
        id = reader.GetInt32(0),
        title = reader.GetString(1),
        capacity = reader.GetInt32(2),
        enrolledCount = reader.GetInt64(3)
    });
});

// 3. POST /api/courses - Tạo khóa học mới
app.MapPost("/api/courses", async (NpgsqlDataSource db, CreateCourseDto dto) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title))
        return Results.BadRequest(new { error = "Tên khóa học (title) không được để trống." });

    if (dto.Capacity <= 0)
        return Results.BadRequest(new { error = "Sĩ số tối đa (capacity) phải lớn hơn 0." });

    var sql = """
        INSERT INTO courses (title, capacity)
        VALUES (@title, @capacity)
        RETURNING id, title, capacity;
        """;

    await using var cmd = db.CreateCommand(sql);
    cmd.Parameters.AddWithValue("title", dto.Title.Trim());
    cmd.Parameters.AddWithValue("capacity", dto.Capacity);

    await using var reader = await cmd.ExecuteReaderAsync();
    await reader.ReadAsync();

    var created = new
    {
        id = reader.GetInt32(0),
        title = reader.GetString(1),
        capacity = reader.GetInt32(2)
    };
    return Results.Created($"/api/courses/{created.id}", created);
});

// 4. GET /api/members - Lấy danh sách học viên
app.MapGet("/api/members", async (NpgsqlDataSource db) =>
{
    var sql = "SELECT id, full_name, email FROM members ORDER BY id;";
    await using var cmd = db.CreateCommand(sql);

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

// 5. POST /api/members - Tạo học viên mới
app.MapPost("/api/members", async (NpgsqlDataSource db, CreateMemberDto dto) =>
{
    if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email))
        return Results.BadRequest(new { error = "Họ tên (fullName) và email không được để trống." });

    var sql = """
        INSERT INTO members (full_name, email)
        VALUES (@fullName, @email)
        RETURNING id, full_name, email;
        """;

    try
    {
        await using var cmd = db.CreateCommand(sql);
        cmd.Parameters.AddWithValue("fullName", dto.FullName.Trim());
        cmd.Parameters.AddWithValue("email", dto.Email.Trim());

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        var created = new
        {
            id = reader.GetInt32(0),
            fullName = reader.GetString(1),
            email = reader.GetString(2)
        };
        return Results.Created($"/api/members/{created.id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == "23505")
    {
        return Results.Conflict(new { error = $"Email '{dto.Email}' đã được đăng ký." });
    }
});

// 6. GET /api/registrations - Xem danh sách đăng ký (kèm tên khóa học & tên học viên)
app.MapGet("/api/registrations", async (NpgsqlDataSource db) =>
{
    var sql = """
        SELECT r.id, r.course_id, c.title AS course_title,
               r.member_id, m.full_name AS member_name, m.email,
               r.status
        FROM registrations r
        JOIN courses c ON r.course_id = c.id
        JOIN members m ON r.member_id = m.id
        ORDER BY r.id;
        """;

    await using var cmd = db.CreateCommand(sql);
    var list = new List<object>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        list.Add(new
        {
            id = reader.GetInt32(0),
            courseId = reader.GetInt32(1),
            courseTitle = reader.GetString(2),
            memberId = reader.GetInt32(3),
            memberName = reader.GetString(4),
            memberEmail = reader.GetString(5),
            status = reader.GetString(6)
        });
    }
    return Results.Ok(list);
});

// 7. POST /api/registrations - Đăng ký khóa học (kiểm tra tồn tại, sĩ số tối đa, trùng lặp)
app.MapPost("/api/registrations", async (NpgsqlDataSource db, CreateRegistrationDto dto) =>
{
    // Kiểm tra khóa học tồn tại và lấy sức chứa (capacity)
    await using var courseCmd = db.CreateCommand("SELECT capacity FROM courses WHERE id = @id;");
    courseCmd.Parameters.AddWithValue("id", dto.CourseId);
    var capObj = await courseCmd.ExecuteScalarAsync();
    if (capObj is null)
        return Results.NotFound(new { error = $"Không tìm thấy khóa học id = {dto.CourseId}." });

    int capacity = (int)capObj;

    // Kiểm tra học viên tồn tại
    await using var memberCmd = db.CreateCommand("SELECT 1 FROM members WHERE id = @id;");
    memberCmd.Parameters.AddWithValue("id", dto.MemberId);
    if (await memberCmd.ExecuteScalarAsync() is null)
        return Results.NotFound(new { error = $"Không tìm thấy học viên id = {dto.MemberId}." });

    // Kiểm tra sĩ số hiện tại (tính các lượt chưa bị hủy)
    await using var countCmd = db.CreateCommand("SELECT COUNT(*) FROM registrations WHERE course_id = @id AND status <> 'cancelled';");
    countCmd.Parameters.AddWithValue("id", dto.CourseId);
    long currentCount = (long)(await countCmd.ExecuteScalarAsync() ?? 0L);
    if (currentCount >= capacity)
        return Results.BadRequest(new { error = "Khóa học đã đủ sĩ số tối đa." });

    // Chèn lượt đăng ký mới (status mặc định hoặc 'confirmed')
    var status = string.IsNullOrWhiteSpace(dto.Status) ? "confirmed" : dto.Status.Trim().ToLower();
    if (status is not ("pending" or "confirmed" or "cancelled"))
        return Results.BadRequest(new { error = "Trạng thái (status) chỉ nhận 'pending', 'confirmed' hoặc 'cancelled'." });

    var insertSql = """
        INSERT INTO registrations (member_id, course_id, status)
        VALUES (@memberId, @courseId, @status)
        RETURNING id, member_id, course_id, status;
        """;

    try
    {
        await using var insertCmd = db.CreateCommand(insertSql);
        insertCmd.Parameters.AddWithValue("memberId", dto.MemberId);
        insertCmd.Parameters.AddWithValue("courseId", dto.CourseId);
        insertCmd.Parameters.AddWithValue("status", status);

        await using var reader = await insertCmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        var created = new
        {
            id = reader.GetInt32(0),
            memberId = reader.GetInt32(1),
            courseId = reader.GetInt32(2),
            status = reader.GetString(3)
        };
        return Results.Created($"/api/registrations/{created.id}", created);
    }
    catch (PostgresException ex) when (ex.SqlState == "23505")
    {
        return Results.Conflict(new { error = "Học viên này đã đăng ký khóa học này trước đó." });
    }
});

// 8. PATCH /api/registrations/{id}/status - Cập nhật trạng thái đăng ký (confirmed / cancelled / pending)
app.MapPatch("/api/registrations/{id:int}/status", async (NpgsqlDataSource db, int id, UpdateStatusDto dto) =>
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
        return Results.NotFound(new { error = $"Không tìm thấy lượt đăng ký id = {id}." });

    return Results.Ok(new
    {
        id = reader.GetInt32(0),
        memberId = reader.GetInt32(1),
        courseId = reader.GetInt32(2),
        status = reader.GetString(3)
    });
});

app.Run();

record CreateCourseDto(string Title, int Capacity);
record CreateMemberDto(string FullName, string Email);
record CreateRegistrationDto(int MemberId, int CourseId, string? Status);
record UpdateStatusDto(string Status);