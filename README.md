# IN4533 — Bài tập 02: EduHub mini (PostgreSQL & REST API)

- **Họ và tên:** Trần Nhựt Quy
- **MSSV:** 0024416959
- **Học phần:** Lập trình Back End (`IN4533`) — Trường Đại học Đồng Tháp
- **Nội dung:** Chương 2 — SQL với PostgreSQL, thiết kế RESTful API và JSON

## Kết quả thực hiện

![Kết quả chạy ba truy vấn SQL](docs/images/BT2.png)

![Kết quả gọi thử API bằng curl](docs/images/API.png)

## Cấu trúc thư mục

```
.
├── sql/
│   ├── 01-schema.sql      # Tạo 3 bảng: members, courses, registrations
│   ├── 02-seed.sql        # Dữ liệu mẫu
│   └── 03-queries.sql     # Ba truy vấn bắt buộc (a), (b), (c)
├── docs/
│   ├── api.md             # Thiết kế REST API + JSON mẫu (Problem Details)
│   ├── requests.md        # Các lệnh curl kiểm thử
│   └── images/            # Ảnh chụp màn hình kết quả
├── src/                   # ASP.NET Core Minimal API (.NET 10 + Npgsql)
├── .gitignore
└── README.md
```

## 1. Cài đặt và kết nối PostgreSQL

### Cách đã cài đặt

- Chạy **PostgreSQL 16** bằng **Docker** (`postgres:16`), ánh xạ cổng `5433` trên máy cục bộ (`localhost:5433`), database `eduhub`.
- Kết nối bằng `psql` (`C:\Program Files\PostgreSQL\18\bin\psql.exe`) hoặc `docker exec -it eduhub-pg psql -U postgres -d eduhub`.

### Tạo container, CSDL và nạp dữ liệu từ đầu

1. Khởi chạy PostgreSQL bằng Docker:

   ```powershell
   docker run -d --name eduhub-pg `
     -e POSTGRES_USER=postgres `
     -e POSTGRES_PASSWORD=<MAT_KHAU_CUA_BAN> `
     -e POSTGRES_DB=eduhub `
     -p 5433:5432 `
     postgres:16
   ```

2. Nạp lần lượt ba tệp SQL theo đúng thứ tự:

   ```powershell
   chcp 65001
   $psql = "C:\Program Files\PostgreSQL\18\bin\psql.exe"
   $env:PGCLIENTENCODING = "UTF8"
   & $psql -h 127.0.0.1 -p 5433 -U postgres -d eduhub -f sql/01-schema.sql
   & $psql -h 127.0.0.1 -p 5433 -U postgres -d eduhub -f sql/02-seed.sql
   & $psql -h 127.0.0.1 -p 5433 -U postgres -d eduhub -f sql/03-queries.sql
   Remove-Item Env:PGCLIENTENCODING
   ```

3. Kết quả mong đợi của `03-queries.sql`:
   - (a) 3 dòng: Nguyễn Văn An, Trần Thị Bình, Lê Hoàng Cường.
   - (b) 4 dòng: khoá 1 → 3, khoá 2 → 2, khoá 3 → 1, khoá 4 → 0.
   - (c) 1 dòng: Võ Thuỳ Em (thành viên chưa đăng ký khoá nào).

## 2. Thiết kế và kiểm thử API

- Thiết kế endpoint và JSON mẫu (RFC 9457 Problem Details): [`docs/api.md`](docs/api.md)
- Các lệnh `curl` cho 4 chức năng và các trường hợp lỗi: [`docs/requests.md`](docs/requests.md)

| Chức năng | Method | URI | Mã thành công | Mã lỗi |
|---|---|---|---|---|
| Xem danh sách đăng ký của khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | 200 | 400, 404 |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | 201 | 400, 404, 409 |
| Xác nhận đăng ký | `PATCH` | `/api/v1/courses/{courseId}/registrations/{registrationId}` | 200 | 400, 404, 409 |
| Huỷ đăng ký | `PATCH` | `/api/v1/courses/{courseId}/registrations/{registrationId}` | 200 | 400, 404, 409 |

API còn có hai endpoint phụ phục vụ giao diện demo: `GET /api/v1/courses` và `GET /api/v1/members`.

## 3. Chạy ASP.NET Core Minimal API (`src/`)

> **Bảo mật:** Không lưu mật khẩu thật trong `appsettings.json` khi đẩy lên GitHub. Truyền chuỗi kết nối qua biến môi trường hoặc `appsettings.Development.json` (đã nằm trong `.gitignore`).

### Cách 1: Truyền qua biến môi trường (khuyên dùng)

```powershell
cd src
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5433;Database=eduhub;Username=postgres;Password=<MAT_KHAU_CUA_BAN>"
dotnet run
```

### Cách 2: Dùng `appsettings.Development.json` (không commit lên Git)

Sao chép `src/appsettings.Development.json.example` thành `src/appsettings.Development.json`, điền mật khẩu PostgreSQL cục bộ rồi chạy:

```powershell
cd src
dotnet run
```

API lắng nghe tại `http://localhost:5000`. Mở `http://localhost:5000/` để xem giao diện demo, hoặc gọi thử:

```powershell
curl -i http://localhost:5000/api/v1/courses/2/registrations
```

Xem đầy đủ các lệnh kiểm thử trong [`docs/requests.md`](docs/requests.md).
