using Microsoft.AspNetCore.Diagnostics;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Missing 'ConnectionStrings:DefaultConnection'. Configure it via environment variable 'ConnectionStrings__DefaultConnection', dotnet user-secrets, or appsettings.Development.json.");
}

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var result = exception is BadHttpRequestException badRequest
            ? BadRequestProblem(context, badRequest.Message)
            : Results.Problem(
                title: "An error occurred while processing your request.",
                statusCode: StatusCodes.Status500InternalServerError,
                instance: context.Request.Path);

        await result.ExecuteAsync(context);
    });
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseStatusCodePages();

// GET /api/v1/courses (phục vụ giao diện demo thuyết trình)
app.MapGet("/api/v1/courses", async (NpgsqlDataSource dataSource) =>
{
    await using var conn = await dataSource.OpenConnectionAsync();

    const string sql = """
        SELECT
            c.id,
            c.title,
            c.capacity,
            COUNT(r.id) FILTER (WHERE r.status <> 'cancelled')::int AS active_count,
            COUNT(r.id) FILTER (WHERE r.status = 'confirmed')::int AS confirmed_count
        FROM courses c
        LEFT JOIN registrations r ON r.course_id = c.id
        GROUP BY c.id, c.title, c.capacity
        ORDER BY c.id ASC;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    var items = new List<CourseSummaryDto>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        items.Add(new CourseSummaryDto(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetInt32(4)));
    }

    return Results.Ok(items);
});

// GET /api/v1/members (phục vụ giao diện demo thuyết trình)
app.MapGet("/api/v1/members", async (NpgsqlDataSource dataSource) =>
{
    await using var conn = await dataSource.OpenConnectionAsync();

    const string sql = """
        SELECT
            m.id,
            m.full_name,
            m.email,
            COUNT(r.id)::int AS registration_count
        FROM members m
        LEFT JOIN registrations r ON r.member_id = m.id
        GROUP BY m.id, m.full_name, m.email
        ORDER BY m.id ASC;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    var items = new List<MemberSummaryDto>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        items.Add(new MemberSummaryDto(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetInt32(3)));
    }

    return Results.Ok(items);
});

var registrationsGroup = app.MapGroup("/api/v1/courses/{courseId:int}/registrations");

// GET /api/v1/courses/{courseId}/registrations
registrationsGroup.MapGet("/", async (int courseId, NpgsqlDataSource dataSource, HttpContext httpContext) =>
{
    if (courseId <= 0)
    {
        return BadRequestProblem(httpContext, "courseId must be a positive integer.");
    }

    await using var conn = await dataSource.OpenConnectionAsync();

    if (!await CourseExistsAsync(conn, courseId))
    {
        return NotFoundProblem(httpContext, $"Course {courseId} was not found.");
    }

    const string sql = """
        SELECT
            r.id,
            r.member_id,
            m.full_name,
            m.email,
            r.course_id,
            r.status,
            r.created_at
        FROM registrations r
        INNER JOIN members m ON m.id = r.member_id
        WHERE r.course_id = @courseId
        ORDER BY r.id ASC;
        """;

    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);

    var items = new List<CourseRegistrationItemDto>();
    await using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        items.Add(new CourseRegistrationItemDto(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4),
            reader.GetString(5),
            reader.GetDateTime(6)));
    }

    return Results.Ok(items);
});

// POST /api/v1/courses/{courseId}/registrations
registrationsGroup.MapPost("/", async (
    int courseId,
    CreateRegistrationRequest request,
    NpgsqlDataSource dataSource,
    HttpContext httpContext) =>
{
    if (courseId <= 0 || request.MemberId <= 0)
    {
        return BadRequestProblem(httpContext, "courseId and memberId must be positive integers.");
    }

    await using var conn = await dataSource.OpenConnectionAsync();

    var capacity = await GetCourseCapacityAsync(conn, courseId);
    if (capacity is null)
    {
        return NotFoundProblem(httpContext, $"Course {courseId} was not found.");
    }

    if (!await MemberExistsAsync(conn, request.MemberId))
    {
        return NotFoundProblem(httpContext, $"Member {request.MemberId} was not found.");
    }

    var activeCount = await CountActiveRegistrationsAsync(conn, courseId);
    if (activeCount >= capacity.Value)
    {
        return ConflictProblem(
            httpContext,
            "https://eduhub.example.edu.vn/errors/course-capacity-reached",
            "Course capacity reached",
            $"Course {courseId} has reached its maximum capacity ({capacity.Value}).");
    }

    const string insertSql = """
        INSERT INTO registrations (member_id, course_id, status)
        VALUES (@memberId, @courseId, 'pending')
        RETURNING id, member_id, course_id, status;
        """;

    try
    {
        await using var cmd = new NpgsqlCommand(insertSql, conn);
        cmd.Parameters.AddWithValue("memberId", request.MemberId);
        cmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        var created = new RegistrationDto(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetString(3));

        return Results.Created(
            $"/api/v1/courses/{courseId}/registrations/{created.Id}",
            created);
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
    {
        return ConflictProblem(
            httpContext,
            "https://eduhub.example.edu.vn/errors/duplicate-registration",
            "Duplicate registration",
            $"Member {request.MemberId} is already registered for course {courseId}.");
    }
});

// PATCH /api/v1/courses/{courseId}/registrations/{registrationId}
registrationsGroup.MapPatch("/{registrationId:int}", async (
    int courseId,
    int registrationId,
    UpdateRegistrationStatusRequest request,
    NpgsqlDataSource dataSource,
    HttpContext httpContext) =>
{
    if (courseId <= 0 || registrationId <= 0)
    {
        return BadRequestProblem(httpContext, "courseId and registrationId must be positive integers.");
    }

    var nextStatus = request.Status?.Trim().ToLowerInvariant();
    if (nextStatus is not ("confirmed" or "cancelled"))
    {
        return BadRequestProblem(httpContext, "status must be 'confirmed' or 'cancelled'.");
    }

    await using var conn = await dataSource.OpenConnectionAsync();

    var capacity = await GetCourseCapacityAsync(conn, courseId);
    if (capacity is null)
    {
        return NotFoundProblem(httpContext, $"Course {courseId} was not found.");
    }

    const string selectSql = """
        SELECT id, member_id, course_id, status
        FROM registrations
        WHERE id = @registrationId AND course_id = @courseId;
        """;

    RegistrationDto? existing = null;
    await using (var selectCmd = new NpgsqlCommand(selectSql, conn))
    {
        selectCmd.Parameters.AddWithValue("registrationId", registrationId);
        selectCmd.Parameters.AddWithValue("courseId", courseId);

        await using var reader = await selectCmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            existing = new RegistrationDto(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetString(3));
        }
    }

    if (existing is null)
    {
        return NotFoundProblem(
            httpContext,
            $"Registration {registrationId} was not found in course {courseId}.");
    }

    if (existing.Status == "cancelled")
    {
        return ConflictProblem(
            httpContext,
            "https://eduhub.example.edu.vn/errors/invalid-status-transition",
            "Invalid status transition",
            $"Registration {registrationId} is already cancelled.");
    }

    if (existing.Status == nextStatus)
    {
        return Results.Ok(existing);
    }

    if (nextStatus == "confirmed")
    {
        var confirmedCount = await CountConfirmedRegistrationsAsync(conn, courseId);
        if (confirmedCount >= capacity.Value)
        {
            return ConflictProblem(
                httpContext,
                "https://eduhub.example.edu.vn/errors/course-capacity-reached",
                "Course capacity reached",
                $"Course {courseId} has reached its confirmed capacity ({capacity.Value}).");
        }
    }

    const string updateSql = """
        UPDATE registrations
        SET status = @status
        WHERE id = @registrationId AND course_id = @courseId
        RETURNING id, member_id, course_id, status;
        """;

    await using var updateCmd = new NpgsqlCommand(updateSql, conn);
    updateCmd.Parameters.AddWithValue("status", nextStatus);
    updateCmd.Parameters.AddWithValue("registrationId", registrationId);
    updateCmd.Parameters.AddWithValue("courseId", courseId);

    await using var updateReader = await updateCmd.ExecuteReaderAsync();
    await updateReader.ReadAsync();

    var updated = new RegistrationDto(
        updateReader.GetInt32(0),
        updateReader.GetInt32(1),
        updateReader.GetInt32(2),
        updateReader.GetString(3));

    return Results.Ok(updated);
});

app.Run();

static async Task<bool> CourseExistsAsync(NpgsqlConnection conn, int courseId)
{
    const string sql = "SELECT EXISTS (SELECT 1 FROM courses WHERE id = @courseId);";
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);
    return (bool)(await cmd.ExecuteScalarAsync() ?? false);
}

static async Task<int?> GetCourseCapacityAsync(NpgsqlConnection conn, int courseId)
{
    const string sql = "SELECT capacity FROM courses WHERE id = @courseId;";
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);
    var result = await cmd.ExecuteScalarAsync();
    return result is int cap ? cap : null;
}

static async Task<bool> MemberExistsAsync(NpgsqlConnection conn, int memberId)
{
    const string sql = "SELECT EXISTS (SELECT 1 FROM members WHERE id = @memberId);";
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("memberId", memberId);
    return (bool)(await cmd.ExecuteScalarAsync() ?? false);
}

static async Task<int> CountActiveRegistrationsAsync(NpgsqlConnection conn, int courseId)
{
    const string sql = """
        SELECT COUNT(*)::int
        FROM registrations
        WHERE course_id = @courseId AND status <> 'cancelled';
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);
    return (int)(await cmd.ExecuteScalarAsync() ?? 0);
}

static async Task<int> CountConfirmedRegistrationsAsync(NpgsqlConnection conn, int courseId)
{
    const string sql = """
        SELECT COUNT(*)::int
        FROM registrations
        WHERE course_id = @courseId AND status = 'confirmed';
        """;
    await using var cmd = new NpgsqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("courseId", courseId);
    return (int)(await cmd.ExecuteScalarAsync() ?? 0);
}

static IResult BadRequestProblem(HttpContext httpContext, string detail) =>
    Results.Problem(
        type: "https://eduhub.example.edu.vn/errors/validation-error",
        title: "Invalid request",
        detail: detail,
        statusCode: StatusCodes.Status400BadRequest,
        instance: httpContext.Request.Path);

static IResult NotFoundProblem(HttpContext httpContext, string detail) =>
    Results.Problem(
        type: "https://eduhub.example.edu.vn/errors/resource-not-found",
        title: "Resource not found",
        detail: detail,
        statusCode: StatusCodes.Status404NotFound,
        instance: httpContext.Request.Path);

static IResult ConflictProblem(HttpContext httpContext, string type, string title, string detail) =>
    Results.Problem(
        type: type,
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status409Conflict,
        instance: httpContext.Request.Path);

public sealed record CreateRegistrationRequest(int MemberId);

public sealed record UpdateRegistrationStatusRequest(string? Status);

public sealed record RegistrationDto(int Id, int MemberId, int CourseId, string Status);

public sealed record CourseSummaryDto(
    int Id,
    string Title,
    int Capacity,
    int ActiveCount,
    int ConfirmedCount);

public sealed record MemberSummaryDto(
    int Id,
    string FullName,
    string Email,
    int RegistrationCount);

public sealed record CourseRegistrationItemDto(
    int Id,
    int MemberId,
    string MemberName,
    string MemberEmail,
    int CourseId,
    string Status,
    DateTime CreatedAt);
