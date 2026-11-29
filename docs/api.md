# Thiết kế REST API - Hệ thống EduHub

## 1. Bảng thiết kế Endpoint

| Chức năng | Method | URI | Mã thành công | Các mã lỗi có thể gặp |
| :--- | :--- | :--- | :--- | :--- |
| Kiểm tra trạng thái API | `GET` | `/` | `200 OK` | - |
| Danh sách khóa học (hỗ trợ tìm kiếm `?q=`) | `GET` | `/api/courses` | `200 OK` | - |
| Chi tiết một khóa học | `GET` | `/api/courses/{id}` | `200 OK` | `404 Not Found` |
| Tạo khóa học mới | `POST` | `/api/courses` | `201 Created` | `400 Bad Request` |
| Danh sách thành viên | `GET` | `/api/members` | `200 OK` | - |
| Tạo thành viên mới | `POST` | `/api/members` | `201 Created` | `400 Bad Request`, `409 Conflict` |
| Danh sách phiếu đăng ký | `GET` | `/api/registrations` | `200 OK` | - |
| Tạo đăng ký khóa học mới | `POST` | `/api/registrations` | `201 Created` | `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| Cập nhật trạng thái đăng ký | `PATCH` | `/api/registrations/{id}/status` | `200 OK` | `400 Bad Request`, `404 Not Found` |

## 2. JSON Request & Response mẫu (Tạo đăng ký)

### Request
`POST /api/registrations`  
`Content-Type: application/json`

```json
{
  "memberId": 4,
  "courseId": 2,
  "status": "confirmed"
}
```

### Response thành công (`201 Created`)
```json
{
  "id": 7,
  "memberId": 4,
  "courseId": 2,
  "status": "confirmed"
}
```

### Response lỗi khi trùng đăng ký (`409 Conflict`)
```json
{
  "error": "Học viên này đã đăng ký khóa học này trước đó."
}
```