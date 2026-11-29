-- (a) Họ tên thành viên và tên khoá học của các phiếu confirmed, sắp xếp theo họ tên
SELECT m.full_name, c.title
FROM registrations r
JOIN members m ON r.member_id = m.id
JOIN courses c ON r.course_id = c.id
WHERE r.status = 'confirmed'
ORDER BY m.full_name ASC;

-- (b) Số phiếu đăng ký của từng khoá học, kể cả khoá chưa có phiếu nào
-- Giải thích: Dùng LEFT JOIN để giữ lại tất cả khóa học bên bảng courses kể cả khi chưa có dòng khớp bên registrations (khi đó COUNT(r.id) trả về 0). Nếu dùng INNER JOIN thì các khóa chưa có ai đăng ký sẽ bị loại bỏ.
SELECT c.title, COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title;

-- (c) Các thành viên chưa đăng ký khoá nào
SELECT m.id, m.full_name, m.email
FROM members m
LEFT JOIN registrations r ON m.id = r.member_id
WHERE r.id IS NULL;