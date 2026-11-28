# Kiểm thử API bằng curl — EduHub mini

> Trước khi chạy các lệnh bên dưới, khởi động API ở cổng `5000` (xem hướng dẫn trong `README.md`) và đảm bảo CSDL đã chạy `01-schema.sql` và `02-seed.sql`.

---

## 1. Xem danh sách đăng ký của khoá học (`GET`)

- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i http://localhost:5000/api/v1/courses/2/registrations
```

---

## 2. Tạo đăng ký mới (`POST`)

- **Mã trạng thái dự kiến:** `201 Created` (tạo phiếu mới `id = 7` cho thành viên `3` vào khoá học `2` với `status = "pending"`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 3}'
```

### Kiểm thử lỗi trùng đăng ký (`409 Conflict` — Problem Details)

Chạy lại đúng lệnh trên một lần nữa:

- **Mã trạng thái dự kiến:** `409 Conflict` (`Content-Type: application/problem+json`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 3}'
```

---

## 3. Xác nhận đăng ký (`PATCH`)

- **Mã trạng thái dự kiến:** `200 OK` (chuyển phiếu đăng ký `id = 2` của khoá `2` từ `pending` sang `confirmed`)

```bash
curl -i -X PATCH http://localhost:5000/api/v1/courses/2/registrations/2 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

---

## 4. Huỷ đăng ký (`PATCH`)

- **Mã trạng thái dự kiến:** `200 OK` (chuyển phiếu đăng ký `id = 6` của khoá `2` sang `cancelled`)

```bash
curl -i -X PATCH http://localhost:5000/api/v1/courses/2/registrations/6 \
  -H "Content-Type: application/json" \
  -d '{"status": "cancelled"}'
```

---

## 5. Kiểm thử trường hợp không tìm thấy (`404 Not Found`)

- **Mã trạng thái dự kiến:** `404 Not Found` (`Content-Type: application/problem+json`)

```bash
curl -i http://localhost:5000/api/v1/courses/999/registrations
```
