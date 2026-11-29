# Kiểm thử API bằng curl

## 1. Xem danh sách đăng ký của khóa học ID = 1
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i http://localhost:5095/api/v1/courses/1/registrations
```

## 2. Tạo đăng ký mới cho khóa học ID = 2
- **Mã trạng thái dự kiến:** `201 Created`

```bash
curl -i -X POST http://localhost:5095/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 4}'
```

## 3. Xác nhận phiếu đăng ký ID = 2
- **Mã trạng thái dự kiến:** `200 OK`

```bash
curl -i -X PATCH http://localhost:5095/api/v1/registrations/2 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

## 4. Hủy phiếu đăng ký ID = 4
- **Mã trạng thái dự kiến:** `204 No Content`

```bash
curl -i -X DELETE http://localhost:5095/api/v1/registrations/4
```