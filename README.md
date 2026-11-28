# IN4533 — Bài tập 02: EduHub mini (PostgreSQL & REST API)

- **Họ và tên:** `<Trần Nhựt Quy>`
- **MSSV:** `<0024416959>`
- **Học phần:** Lập trình Back End (`IN4533`) — Trường Đại học Đồng Tháp

---

## 1. Cách cài đặt và kết nối PostgreSQL

### Cách đã cài đặt
- Chạy **PostgreSQL 16** bằng **Docker** (`postgres:16`) ánh xạ cổng `5433` trên máy cục bộ (`localhost:5433`, database `eduhub`).
- Kết nối bằng công cụ dòng lệnh `psql` (`C:\Program Files\PostgreSQL\18\bin\psql.exe`) hoặc `docker exec -it eduhub-pg psql -U postgres -d eduhub`.

### Tạo container, CSDL và nạp dữ liệu từ đầu

1. Khởi chạy PostgreSQL container bằng Docker:
   ```powershell
   docker run -d --name eduhub-pg `
     -e POSTGRES_USER=postgres `
     -e POSTGRES_PASSWORD=<MAT_KHAU_CUA_BAN> `
     -e POSTGRES_DB=eduhub `
     -p 5433:5432 `
     postgres:16
   ```
2. Chạy lần lượt 3 tệp SQL theo thứ tự:
   ```powershell
   chcp 65001
   $psql = "C:\Program Files\PostgreSQL\18\bin\psql.exe"
   $env:PGCLIENTENCODING = "UTF8"
   & $psql -h 127.0.0.1 -p 5433 -U postgres -d eduhub -f sql/01-schema.sql
   & $psql -h 127.0.0.1 -p 5433 -U postgres -d eduhub -f sql/02-seed.sql
   & $psql -h 127.0.0.1 -p 5433 -U postgres -d eduhub -f sql/03-queries.sql
   Remove-Item Env:PGPASSWORD, Env:PGCLIENTENCODING
   ```
3. Chụp ảnh màn hình kết nối thành công và kết quả chạy truy vấn lưu vào `docs/images/`.

---

## 2. Tài liệu thiết kế & Kiểm thử API

- Thiết kế endpoint và JSON mẫu (RFC 9457 Problem Details): [`docs/api.md`](docs/api.md)
- Các lệnh `curl` kiểm thử 4 chức năng và trường hợp lỗi: [`docs/requests.md`](docs/requests.md)

---

## 3. Cách chạy ASP.NET Core Minimal API (`src/`)

> **Bảo mật:** Không lưu mật khẩu thật trong `appsettings.json` khi đẩy lên GitHub. Hãy truyền chuỗi kết nối qua biến môi trường hoặc `appsettings.Development.json` (đã nằm trong `.gitignore`).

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

API sẽ lắng nghe tại `http://localhost:5000`. Xem các lệnh gọi thử trong [`docs/requests.md`](docs/requests.md) và chụp ảnh kết quả lưu vào `docs/images/`.
