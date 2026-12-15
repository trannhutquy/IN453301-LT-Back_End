# EduHub.Api - Ch03B

Bài tập chương 3 phần B môn **IN4533 — Lập trình Back End**: thêm **cache**, **API client có resilience**, **xác thực JWT** và **phân quyền** vào Web API ASP.NET Core (.NET 10, EF Core 10, PostgreSQL, Redis).

- **Sinh viên:** Trần Nhựt Quy
- **MSSV:** 0024416959
- **Học kỳ:** 1, năm học 2026 – 2027

## Công nghệ

.NET 10 · ASP.NET Core Controller · EF Core 10 + `Npgsql.EntityFrameworkCore.PostgreSQL` · `IMemoryCache` + Redis (`Microsoft.Extensions.Caching.StackExchangeRedis`) · Output Caching · `Microsoft.Extensions.Http.Resilience` (Polly) · ASP.NET Core Identity + JWT Bearer · `Microsoft.AspNetCore.OpenApi` + Scalar · PostgreSQL 16, Redis 7.

## Chức năng

- CRUD khoá học, thành viên, đăng ký (nền Ch03A) với kiểm tra dữ liệu và Problem Details.
- **Cache chi tiết khoá học** trong RAM (TTL tuyệt đối 5 phút, trượt 1 phút); xoá sau PUT, DELETE và sau mỗi thay đổi đăng ký.
- **Cache danh sách khoá học** trong Redis (TTL 2 phút), khoá gồm `search`, `page`, `size`; vô hiệu hoá bằng khoá phiên bản, không quét khoá.
- **Output Caching** cho `GET /api/courses/catalog` (60 giây, tag `courses`) + `Cache-Control: public,max-age=30`; xoá tag sau mọi thao tác ghi.
- **Typed `HttpClient`** gọi API thời tiết với timeout, retry mũ có jitter, không retry method ghi, circuit breaker; lỗi trả 502/503/504.
- **Đăng ký / đăng nhập / me** bằng Identity + JWT; sai email và sai mật khẩu trả cùng một câu 401.
- **Phân quyền**: policy `AdminOnly` (role Admin) và `CanDeleteCourses` (claim `Permission = courses.delete`); CORS chỉ cho `http://localhost:5173`.

## Yêu cầu

- .NET SDK 10.
- PostgreSQL 14+ và Redis 7. Chưa có thì chạy `docker compose up -d` (PostgreSQL cổng 5432, CSDL `eduhub_ch03b`; Redis cổng 6379 — mật khẩu mẫu chỉ dùng cho máy local).

## Chạy

```bash
docker compose up -d          # PostgreSQL + Redis (hoặc dùng dịch vụ có sẵn)
dotnet run                    # Development: tự áp dụng migration, nạp dữ liệu mẫu và tạo tài khoản Admin
```

- API: `http://localhost:5081`
- Scalar: `http://localhost:5081/scalar/v1` · OpenAPI: `http://localhost:5081/openapi/v1.json`

Dùng CSDL/Redis khác thì đặt biến môi trường, không sửa mật khẩu thật vào tệp commit:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=eduhub_ch03b;Username=postgres;Password=..."
export Redis__ConnectionString="localhost:6379"
```

Khoá ký JWT trong `appsettings.Development.json` chỉ dành cho máy học tập. Ngoài Development, ứng dụng dừng nếu thiếu `Jwt:SecretKey`; đặt khoá thật bằng user-secrets hoặc biến `Jwt__SecretKey` (tối thiểu 32 ký tự).

## Migration

Hai migration có sẵn từ starter: `InitialCreate` (3 bảng nghiệp vụ) và `AddIdentity` (bảng Identity). Chạy:

```bash
dotnet tool restore
dotnet dotnet-ef database update
```

## Cấu trúc

```
Caching/       tên policy/tag của Output Caching
Controllers/   Courses, Members, Registrations, Auth, Weather
Data/          AppDbContext (IdentityDbContext), Configurations, Repository, Seeder
Diagnostics/   bộ đếm câu SQL (chỉ Development) cho smoke test
Domain/        Course, Member, Registration, IClock
Dtos/          request/response DTO + Data Annotations
FakeWeather/   API thời tiết giả (chỉ Development)
Mapping/       Entity <-> DTO
Middleware/    RequestTimingMiddleware
Migrations/    InitialCreate, AddIdentity
Security/      tên policy phân quyền
Services/      nghiệp vụ, CourseCache, TokenService
Weather/       typed HttpClient
scripts/       smoke.sh
docs/          kết quả kiểm thử, ảnh minh chứng
```

## Endpoint

| Method | URI | Quyền | Mã |
|---|---|---|---|
| GET | `/api/courses?search=&page=1&size=10` | công khai | 200, 400 |
| GET | `/api/courses/{id}` | công khai | 200, 404 |
| GET | `/api/courses/catalog` | công khai | 200 |
| POST | `/api/courses` | Admin | 201, 400, 401, 403, 409 |
| PUT | `/api/courses/{id}` | Admin | 200, 400, 401, 403, 404, 409 |
| DELETE | `/api/courses/{id}` | claim `courses.delete` | 204, 401, 403, 404, 409 |
| GET, POST | `/api/members` · GET `/api/members/{id}` | Admin | 200, 201, 400, 401, 403, 404, 409 |
| GET | `/api/courses/{courseId}/registrations?status=` | Admin | 200, 401, 403, 404 |
| POST | `/api/courses/{courseId}/registrations` | đã đăng nhập | 201, 400, 401, 404, 409 |
| PATCH | `/api/registrations/{id}` | đã đăng nhập | 200, 400, 401, 404, 409 |
| POST | `/api/auth/register` | công khai | 201, 400, 409 |
| POST | `/api/auth/login` | công khai | 200, 400, 401 |
| GET | `/api/auth/me` | đã đăng nhập | 200, 401 |
| GET | `/api/weather?lat=&lon=` | công khai | 200, 502, 503, 504 |

## Kiểm thử

- `dotnet build`: **0 error** (còn cảnh báo bảo mật NuGet từ các gói có sẵn trong starter).
- `scripts/smoke.sh` (API ở Development, PostgreSQL + Redis đang chạy): **68/68 PASS** — xem [`docs/smoke-result.txt`](docs/smoke-result.txt).
  - T1 (8): cache hit không chạy SQL, xoá cache sau PUT/đăng ký/DELETE.
  - T2 (7): Redis thật, hit không SQL, vô hiệu hoá sau ghi, `size` nằm trong khoá.
  - T3 (6): `Cache-Control`, hit không SQL, xoá tag sau POST/PUT/DELETE.
  - T4 (12): retry, 502/503/504 với API thời tiết giả.
  - T5 (17): đăng ký, đăng nhập, `me`, token hết hạn/bị sửa/bị ký sai đều 401.
  - T6 (18): 401/403/200-201-204 theo role/claim, CORS đúng origin.

Ảnh chụp kết quả chạy smoke test thành công (68/68 PASS):

![Smoke test 68/68 PASS](docs/images/smoke-result.png)

> Ghi chú môi trường Windows: `curl` trong Git Bash có thể làm hỏng ký tự UTF-8 khi dùng `-d`. Các request của smoke dùng dữ liệu ASCII nên không gặp lỗi; nếu gọi tay với tiếng Việt, dùng `--data-binary @file` hoặc chạy trên Linux/WSL.

## Các nhiệm vụ

| Mã | Nội dung | Trạng thái |
|---|---|---|
| ch3b-T1 | `IMemoryCache` cache-aside cho chi tiết khoá học + `RemoveDetail` | Hoàn thành |
| ch3b-T2 | Redis `IDistributedCache` cho danh sách, khoá gồm tham số, khoá phiên bản | Hoàn thành |
| ch3b-T3 | Output Caching + `Cache-Control` cho catalog, `EvictByTagAsync` | Hoàn thành |
| ch3b-T4 | Typed `HttpClient`, `AddStandardResilienceHandler`, 502/503/504 | Hoàn thành |
| ch3b-T5 | Identity + JWT: register, login, me, kiểm tra token | Hoàn thành |
| ch3b-T6 | Policy Admin/Claim, `[Authorize]`, CORS đúng origin | Hoàn thành |

**Challenge ch3b-T7:** chưa làm (điểm thưởng, không bắt buộc). Có thể chọn xUnit cho `WeatherClient`, RabbitMQ/Kafka cho sự kiện đăng ký, hoặc `HybridCache`/refresh token.

## Điểm đáng chú ý

- Cache chỉ lưu kết quả **không null**; dữ liệu không tìm thấy không bao giờ vào cache.
- Redis lỗi thì ghi log và đọc CSDL — cache không được làm sập API.
- Danh sách khoá học dùng khoá phiên bản (`courses:list:version`) nên vô hiệu hoá O(1), không quét `KEYS`.
- `UseCors` đứng **trước** `UseAuthentication`/`UseAuthorization` để cả phản hồi 401 vẫn mang header CORS.
- `[Authorize]` dùng policy/claim chứ không kiểm tra role rải rác trong controller.
