# Thiết kế REST API — EduHub mini

Base URL: `/api/v1`

Tất cả tài nguyên sử dụng danh từ số nhiều (`courses`, `registrations`), không chứa động từ trong URI. Hành động thay đổi trạng thái phiếu đăng ký (`confirmed`, `cancelled`) được thực hiện thông qua `PATCH` lên tài nguyên phiếu đăng ký cụ thể kèm trường `status` trong JSON body.

---

## 2.1. Bảng thiết kế các endpoint cho `registrations`

| Chức năng | Method | URI | Request Body | Mã thành công | Các mã lỗi có thể gặp |
|---|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | Không có | `200 OK` | `400 Bad Request` (`courseId` không hợp lệ), `404 Not Found` (không tìm thấy khoá học) |
| Tạo đăng ký mới cho khoá học | `POST` | `/api/v1/courses/{courseId}/registrations` | `{ "memberId": 3 }` | `201 Created` | `400 Bad Request` (JSON sai định dạng / `memberId <= 0`), `404 Not Found` (khoá học hoặc thành viên không tồn tại), `409 Conflict` (thành viên đã đăng ký khoá học này hoặc khoá học đã đủ chỉ tiêu) |
| Xác nhận đăng ký | `PATCH` | `/api/v1/courses/{courseId}/registrations/{registrationId}` | `{ "status": "confirmed" }` | `200 OK` | `400 Bad Request` (trạng thái không hợp lệ), `404 Not Found` (không tìm thấy khoá học hoặc phiếu đăng ký), `409 Conflict` (phiếu đã huỷ trước đó hoặc khoá học đã đủ chỗ) |
| Huỷ đăng ký | `PATCH` | `/api/v1/courses/{courseId}/registrations/{registrationId}` | `{ "status": "cancelled" }` | `200 OK` | `400 Bad Request` (trạng thái không hợp lệ), `404 Not Found` (không tìm thấy khoá học hoặc phiếu đăng ký), `409 Conflict` (phiếu đã ở trạng thái `cancelled`) |

---

## 2.2. JSON Request & Response mẫu (Tạo đăng ký)

### Request

```http
POST /api/v1/courses/2/registrations HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "memberId": 3
}
```

### Response thành công (`201 Created`)

```http
HTTP/1.1 201 Created
Location: /api/v1/courses/2/registrations/7
Content-Type: application/json; charset=utf-8

{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "pending"
}
```

### Response lỗi trùng đăng ký (`409 Conflict` — Problem Details RFC 9457)

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json; charset=utf-8

{
  "type": "https://eduhub.example.edu.vn/errors/duplicate-registration",
  "title": "Duplicate registration",
  "status": 409,
  "detail": "Member 3 is already registered for course 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```
