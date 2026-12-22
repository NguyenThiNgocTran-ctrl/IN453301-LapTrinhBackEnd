# Lệnh kiểm thử API (curl)

```bash
# 1. Xem danh sách đăng ký của khoá học 2 -> dự kiến 200 OK
curl -i http://localhost:5000/api/v1/courses/2/registrations

# 2. Tạo đăng ký mới cho thành viên 4 vào khoá học 2 -> dự kiến 201 Created (gọi lại lần 2 -> 409 Conflict)
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 4}'

# 3. Xác nhận đăng ký (ví dụ id = 2 đang ở trạng thái 'pending') -> dự kiến 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'

# 4. Huỷ đăng ký (ví dụ id = 2) -> dự kiến 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
  -H "Content-Type: application/json" \
  -d '{"status": "cancelled"}'
  ```