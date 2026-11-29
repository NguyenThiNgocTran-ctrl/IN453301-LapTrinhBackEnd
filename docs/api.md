# Thiết kế REST API - Hệ thống EduHub

## 1. Bảng thiết kế Endpoint (`registrations`)

| Chức năng | Method | URI | Mã thành công | Các mã lỗi có thể gặp |
| :--- | :--- | :--- | :--- | :--- |
| Xem danh sách đăng ký của một khóa học | `GET` | `/api/v1/courses/{courseId}/registrations` | `200 OK` | `404 Not Found` |
| Tạo đăng ký mới | `POST` | `/api/v1/courses/{courseId}/registrations` | `201 Created` | `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` | `200 OK` | `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| Hủy đăng ký | `DELETE` | `/api/v1/registrations/{id}` | `204 No Content` | `404 Not Found` |

## 2. JSON Request & Response mẫu (Tạo đăng ký)

### Request
`POST /api/v1/courses/2/registrations`  
`Content-Type: application/json`

```json
{
  "memberId": 3
}
```

### Response thành công (`201 Created`)
```json
{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "pending"
}
```

### Response lỗi trùng đăng ký (`409 Conflict` - Problem Details RFC 9457)
`Content-Type: application/problem+json`

```json
{
  "type": "https://eduhub.example.com/probs/duplicate-registration",
  "title": "Đăng ký bị trùng lặp",
  "status": 409,
  "detail": "Thành viên có mã 3 đã đăng ký khóa học có mã 2 trước đó."
}
```