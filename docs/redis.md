# Phần 1.1 — Redis bằng Docker và redis-cli

<!-- TODO(bt03-1.1): ghi cách em dựng Redis (docker run hay docker compose) -->

## Lệnh đã chạy và kết quả

<!-- TODO(bt03-1.1): chạy trong redis-cli và chép lại lệnh + kết quả thật của máy em:
     PING, SET, GET, EXPIRE, TTL (gõ 2 lần cách nhau vài giây), SET ... EX 5 rồi GET sau 5 giây,
     INCR (2 lần), DEL, rồi GET và TTL của key vừa xoá. Mỗi lệnh một dòng: lệnh | kết quả | ý nghĩa. -->

| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | | |

## Key của API trong Redis

<!-- TODO(bt03-1.2): sau khi gọi GET /api/v1/courses, dùng SCAN 0 MATCH eduhub:* và TTL để cho thấy
     key của API và TTL của nó. Sau một POST thành công, cho thấy key đã bị xoá (EXISTS trả 0). -->

Ảnh chụp: `docs/images/redis-cli.png`, `docs/images/x-cache.png`.
