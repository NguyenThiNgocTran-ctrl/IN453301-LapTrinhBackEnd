-- Thêm 4 thành viên (thành viên thứ 4 chưa đăng ký khóa nào)
INSERT INTO members (full_name, email) VALUES
('Nguyễn Văn An', 'an.nguyen@example.com'),
('Trần Thị Bình', 'binh.tran@example.com'),
('Lê Hoàng Cường', 'cuong.le@example.com'),
('Phạm Minh Dung', 'dung.pham@example.com');

-- Thêm 3 khóa học (khóa thứ 3 chưa có phiếu đăng ký nào)
INSERT INTO courses (title, capacity) VALUES
('Lập trình Back End với C#', 30),
('Cơ sở dữ liệu PostgreSQL', 25),
('Thiết kế RESTful API', 20);

-- Thêm 6 phiếu đăng ký với đủ 3 trạng thái: pending, confirmed, cancelled
INSERT INTO registrations (member_id, course_id, status) VALUES
(1, 1, 'confirmed'),
(1, 2, 'pending'),
(2, 1, 'confirmed'),
(2, 2, 'cancelled'),
(3, 1, 'pending'),
(3, 2, 'confirmed');