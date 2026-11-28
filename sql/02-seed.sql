-- sql/02-seed.sql
-- Dữ liệu mẫu: 5 thành viên (thành viên #5 chưa đăng ký khoá nào),
-- 4 khoá học (khoá #4 chưa có phiếu nào), 6 phiếu đăng ký đủ 3 trạng thái.

SET client_encoding TO 'UTF8';

INSERT INTO members (full_name, email) VALUES
    ('Nguyễn Văn An', 'an.nguyen@eduhub.edu.vn'),
    ('Trần Thị Bình', 'binh.tran@eduhub.edu.vn'),
    ('Lê Hoàng Cường', 'cuong.le@eduhub.edu.vn'),
    ('Phạm Minh Dung', 'dung.pham@eduhub.edu.vn'),
    ('Võ Thuỳ Em', 'em.vo@eduhub.edu.vn');

INSERT INTO courses (title, capacity) VALUES
    ('Cơ sở dữ liệu PostgreSQL thực chiến', 30),
    ('Thiết kế RESTful API với ASP.NET Core', 25),
    ('Lập trình Web cơ bản', 20),
    ('Docker cho lập trình viên Back End', 15);

INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (1, 2, 'pending'),
    (2, 1, 'confirmed'),
    (2, 3, 'cancelled'),
    (3, 1, 'confirmed'),
    (4, 2, 'pending');
