-- sql/03-queries.sql

-- (a) Họ tên + tên khoá học của mọi đăng ký có trạng thái 'confirmed', sắp xếp theo tên thành viên.
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name;

-- (b) Số lượng đăng ký của mỗi khoá học, kể cả khoá chưa có đăng ký nào.
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title; -- Dùng LEFT JOIN để giữ lại cả những khoá học chưa có bản ghi nào trong registrations (COUNT sẽ trả 0); nếu dùng INNER JOIN các khoá đó sẽ bị loại bỏ.

-- (c) Thành viên chưa đăng ký khoá học nào.
SELECT m.id, m.full_name, m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL;