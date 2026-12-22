# EduHub mini — Bài tập 02 (starter)

Khung bài làm cho [Bài tập 02](../../../02_Bai-tap/bai-tap-02-csdl-api.html), môn **IN4533 — Lập trình Back End**. Em hoàn thiện các chỗ có ghi chú `TODO(bt02-…)`.

```
sql/01-schema.sql   sql/02-seed.sql   sql/03-queries.sql   # Phần 1
docs/api.md         docs/requests.md                        # Phần 2 và 3.1
src/                Minimal API (khung)                     # Phần 3.2
docker-compose.yml  PostgreSQL cho máy chưa cài sẵn
```

Tìm việc cần làm: `grep -rn "TODO(bt02" .` (hoặc Ctrl+Shift+F trong VS Code).

## Bắt đầu

1. Cài PostgreSQL theo một trong ba cách (ghi cách em chọn vào `README.md` bài nộp):
   - Docker: `docker compose up -d` (CSDL `eduhub_bt02`, người dùng và mật khẩu `postgres`, cổng 5432);
   - cài trực tiếp rồi `createdb eduhub_bt02`;
   - dịch vụ trực tuyến, đặt connection string vào biến `ConnectionStrings__Default`.
2. Nạp CSDL: `docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/01-schema.sql` (rồi `02-seed.sql`, `03-queries.sql`).
3. Chạy API (cần .NET SDK 10): `cd src && dotnet run` → `http://localhost:5000`.

Khung hiện biên dịch được; endpoint `GET` trả `501 Not Implemented` cho tới khi em làm xong `TODO(bt02-3.2)`.

## Nộp bài

Kho GitHub công khai `IN4533-BT02-<MSSV>` theo cấu trúc trong đề; thêm ảnh chụp màn hình vào `docs/images/`. Không đưa mật khẩu thật lên GitHub.
