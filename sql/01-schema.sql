-- Xóa bảng cũ nếu đã tồn tại để đảm bảo chạy lại từ đầu không bị lỗi
DROP TABLE IF EXISTS registrations;
DROP TABLE IF EXISTS courses;
DROP TABLE IF EXISTS members;

-- Bảng thành viên
CREATE TABLE members (
    id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    email     VARCHAR(150) NOT NULL UNIQUE
);

-- Bảng khóa học
CREATE TABLE courses (
    id       INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title    VARCHAR(150) NOT NULL,
    capacity INT NOT NULL CHECK (capacity > 0)
);

-- Bảng phiếu đăng ký
CREATE TABLE registrations (
    id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    member_id INT NOT NULL REFERENCES members(id) ON DELETE CASCADE,
    course_id INT NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
    status    VARCHAR(20) NOT NULL DEFAULT 'pending' 
              CHECK (status IN ('pending', 'confirmed', 'cancelled')),
    UNIQUE (member_id, course_id)
);