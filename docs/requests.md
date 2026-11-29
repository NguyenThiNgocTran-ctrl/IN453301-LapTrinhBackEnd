# Kiểm thử API bằng curl và PowerShell

## 1. Lấy danh sách khóa học
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i http://localhost:5095/api/courses
```

## 2. Tạo đăng ký khóa học mới (Thành viên ID = 4 đăng ký Khóa học ID = 2)
- **Mã trạng thái dự kiến:** `201 Created`

```bash
curl -i -X POST http://localhost:5095/api/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 4, "courseId": 2, "status": "confirmed"}'
```

## 3. Cập nhật trạng thái phiếu đăng ký ID = 2 sang `confirmed`
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i -X PATCH http://localhost:5095/api/registrations/2/status \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

## 4. Lấy danh sách toàn bộ phiếu đăng ký
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i http://localhost:5095/api/registrations
```