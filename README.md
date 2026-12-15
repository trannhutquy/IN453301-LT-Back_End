# EduHub.Api - Ch03

Bài tập chương 3 môn **IN4533 — Lập trình Back End**: Web API bằng **ASP.NET Core (Controller-based) trên .NET 10**, **EF Core 10 + PostgreSQL**.

- **Sinh viên:** Trần Nhựt Quy
- **MSSV:** 0024416959
- **Học kỳ:** 1, năm học 2026 – 2027

## Công nghệ

.NET 10 · EF Core 10.0 + `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0 · `Microsoft.AspNetCore.OpenApi` 10.0 · Scalar.AspNetCore 3.3 · `dotnet-ef` 10.0 (công cụ cục bộ).

## Chức năng

- CRUD khoá học: danh sách (tìm kiếm, phân trang), xem chi tiết, tạo, sửa, xoá.
- Thành viên: danh sách, xem chi tiết, tạo (chặn trùng email).
- Đăng ký khoá học: đăng ký, xem danh sách theo khoá (lọc theo trạng thái), xác nhận/huỷ.
- Kiểm tra dữ liệu bằng Data Annotations; lỗi trả `application/problem+json`.
- EF Core migration, dữ liệu mẫu, OpenAPI + Scalar.

## Yêu cầu

- .NET SDK 10.
- PostgreSQL 14 trở lên. Chưa có thì chạy `docker compose up -d` (tạo CSDL `eduhub`, người dùng/mật khẩu `postgres`, cổng 5432 — chỉ dùng cho máy local).

## Chạy

```bash
dotnet run                # môi trường Development: tự áp dụng migration và nạp dữ liệu mẫu
```

- API: `http://localhost:5080`
- Tài liệu thử API (Scalar): `http://localhost:5080/scalar/v1`
- Tệp OpenAPI: `http://localhost:5080/openapi/v1.json`

Dùng CSDL khác thì đặt biến môi trường, không sửa mật khẩu thật vào tệp commit:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=..."
```

## Migration

```bash
dotnet tool restore                          # cài dotnet-ef 10 theo .config/dotnet-tools.json (một lần)
dotnet dotnet-ef database update             # áp dụng migration
dotnet dotnet-ef migrations add <Tên>        # sinh migration sau khi sửa Entity hoặc cấu hình
```

Migration `InitialCreate` đã có trong `Migrations/`.

## Cấu trúc

```
Controllers/   nhận request, trả JSON và mã trạng thái (không chạm DbContext)
Dtos/          Request DTO (Data Annotations) và Response DTO
Services/      nghiệp vụ, ServiceResult (NotFound/Conflict) — không biết HTTP
Domain/        Course, Member, Registration, IClock — lõi, không phụ thuộc EF Core
Data/          AppDbContext, Configurations (Fluent API), CourseRepository, DbSeeder
Mapping/       Entity <-> DTO (viết tay)
Middleware/    RequestTimingMiddleware
Migrations/    do dotnet ef sinh ra
scripts/       smoke.sh
docs/          kết quả kiểm thử, ảnh minh chứng
```

Quy tắc phụ thuộc: `Controllers → Services → Data/Domain`; `Domain` không phụ thuộc ai.

## Các endpoint

| Method | URI | Mã |
|---|---|---|
| GET | `/api/courses?search=&page=1&size=10` | 200, 400 |
| GET | `/api/courses/{id}` | 200, 404 |
| POST | `/api/courses` | 201, 400, 409 (trùng tên) |
| PUT | `/api/courses/{id}` | 200, 400, 404, 409 |
| DELETE | `/api/courses/{id}` | 204, 404, 409 (còn đăng ký) |
| GET, POST | `/api/members` · GET `/api/members/{id}` | 200, 201, 400, 404, 409 (trùng email) |
| GET | `/api/courses/{courseId}/registrations?status=` | 200, 404 |
| POST | `/api/courses/{courseId}/registrations` | 201, 400, 404, 409 (đã đăng ký hoặc hết chỗ) |
| PATCH | `/api/registrations/{id}` (`{"status":"confirmed"}` hoặc `"cancelled"`) | 200, 400, 404, 409 |

## Kiểm thử

- `dotnet build`: **0 warning, 0 error**.
- `scripts/smoke.sh` trên CSDL trống: **39/39 PASS** — xem [`docs/smoke-result.txt`](docs/smoke-result.txt).
- Cấu trúc CSDL sau migration (bảng, chỉ mục duy nhất, FK `RESTRICT`, `CHECK`): [`docs/db-schema.txt`](docs/db-schema.txt).
- `GET /api/courses` chỉ chạy **một** câu SQL (đếm đăng ký bằng truy vấn con): [`docs/sql-course-list.txt`](docs/sql-course-list.txt).

Ảnh chụp kết quả chạy smoke test thành công (39/39 PASS):

![Smoke test 39/39 PASS](docs/images/smoke-result.png)

![Scalar UI](docs/images/scalar.png)

> Ghi chú khi chạy trên Windows: `curl` trong Git Bash có thể làm hỏng ký tự tiếng Việt khi dùng `-d` (ví dụ tên khoá "Lập trình Web"). Chạy `scripts/smoke.sh` trên Linux/WSL, hoặc dùng `--data-binary @file`. Đây là vấn đề của môi trường, không phải của API.

## Các nhiệm vụ

| Mã | Nội dung | Trạng thái |
|---|---|---|
| ch3a-T1 | `Program.cs`: controller, Problem Details, OpenAPI + Scalar, DbContext, DI, pipeline | Hoàn thành |
| ch3a-T2 | Request DTO + Data Annotations; mapping Entity ↔ DTO | Hoàn thành |
| ch3a-T3 | `AppDbContext`, Fluent API, migration `InitialCreate` | Hoàn thành |
| ch3a-T4 | CRUD khoá học: repository, service, controller | Hoàn thành |
| ch3a-T5 | Thành viên và đăng ký (201, 404, 409) | Hoàn thành |
| ch3a-T6 | LINQ không N+1, tìm kiếm, phân trang, `[ProducesResponseType]` | Hoàn thành |

## Điểm đáng chú ý

- Mọi lỗi đều là `application/problem+json`: 400 do `[ApiController]` tự sinh, 404/409 do `ResultExtensions`, 500 do `UseExceptionHandler`.
- Danh sách khoá học đếm số đăng ký bằng **một** câu SQL (truy vấn con tương quan), không phải một truy vấn cho mỗi khoá.
- `registrations.Status` lưu chuỗi chữ thường (`pending`, `confirmed`, `cancelled`) và có `CHECK`; khoá ngoại `Restrict`; `UNIQUE (CourseId, MemberId)` là chốt chặn cuối cho đăng ký trùng khi hai request đến cùng lúc.
