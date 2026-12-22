# Thiết kế REST API — registrations

| Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | GET | `/api/v1/courses/{courseId}/registrations` | `200 OK` | `404 Not Found` (khoá học không tồn tại) |
| Tạo đăng ký | POST | `/api/v1/courses/{courseId}/registrations` | `201 Created` | `400 Bad Request` (dữ liệu không hợp lệ), `404 Not Found` (khoá học/thành viên không tồn tại), `409 Conflict` (đã đăng ký trùng hoặc khoá đã đủ chỗ) |
| Xác nhận đăng ký | PATCH | `/api/v1/registrations/{id}` | `200 OK` | `400 Bad Request` (trạng thái gửi lên sai), `404 Not Found` (đăng ký không tồn tại), `409 Conflict` (chuyển trạng thái không hợp lệ) |
| Huỷ đăng ký | PATCH | `/api/v1/registrations/{id}` | `200 OK` | `400 Bad Request` (trạng thái gửi lên sai), `404 Not Found` (đăng ký không tồn tại), `409 Conflict` (đăng ký đã bị huỷ trước đó) |

## JSON mẫu cho chức năng tạo đăng ký

**Request (`POST /api/v1/courses/2/registrations`):**

```json
{
  "memberId": 4
}
```

**Response thành công (`201 Created`, kèm header `Location: /api/v1/registrations/8`):**

```json
{
  "id": 8,
  "memberId": 4,
  "courseId": 2,
  "status": "pending"
}
```

**Response lỗi trùng đăng ký (`409 Conflict`, Problem Details RFC 9457, `Content-Type: application/problem+json`):**

```json
{
  "type": "[https://tools.ietf.org/html/rfc9110#section-15.5.10](https://tools.ietf.org/html/rfc9110#section-15.5.10)",
  "title": "Duplicate registration",
  "status": 409,
  "detail": "Member 1 has already registered for course 2."
}
```