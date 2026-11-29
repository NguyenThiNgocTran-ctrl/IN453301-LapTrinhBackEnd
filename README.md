# Bài tập 02: EduHub mini cơ sở dữ liệu PostgreSQL và REST API

- **Họ và tên:** Nguyễn Thị Ngọc Trân
- **MSSV:** 0022419392
- **Học phần:** Lập trình Back End (IN4533)

## 1. Cách cài đặt và kết nối PostgreSQL

1. Khởi chạy container PostgreSQL bằng Docker:
   ```bash
   docker run --name eduhub-db -e POSTGRES_PASSWORD=1234 -e POSTGRES_DB=eduhub -p 5432:5432 -d postgres:16
   ```

2. Nạp cấu trúc bảng và dữ liệu mẫu chuẩn UTF-8 vào cơ sở dữ liệu `eduhub`:
   ```bash
   docker cp sql/01-schema.sql eduhub-db:/tmp/01-schema.sql
   docker cp sql/02-seed.sql eduhub-db:/tmp/02-seed.sql
   docker exec -i eduhub-db psql -U postgres -d eduhub -f /tmp/01-schema.sql -f /tmp/02-seed.sql
   ```

3. Chạy các câu truy vấn kiểm tra dữ liệu (`sql/03-queries.sql`):
   ```bash
   docker cp sql/03-queries.sql eduhub-db:/tmp/03-queries.sql
   docker exec -i eduhub-db psql -U postgres -d eduhub -f /tmp/03-queries.sql
   ```

## 2. Cách chạy ứng dụng REST API (.NET Minimal API)

1. Di chuyển vào thư mục mã nguồn và chạy dự án:
   ```bash
   cd src/EduHubApi
   dotnet run
   ```
2. API mặc định lắng nghe tại địa chỉ: `http://localhost:5095`
3. Xem chi tiết tài liệu thiết kế API tại [Tài liệu thiết kế API](docs/api.md) và các lệnh kiểm thử mẫu tại [Tài liệu kiểm thử API](docs/requests.md).

## 3. Minh họa kết quả thực hiện

### Kết nối cơ sở dữ liệu PostgreSQL và nạp dữ liệu mẫu
![Kết nối PostgreSQL](docs/images/db-connect.png)

### Kiểm thử gọi REST API trả về dữ liệu từ PostgreSQL
![Kiểm thử REST API](docs/images/api-test.png)