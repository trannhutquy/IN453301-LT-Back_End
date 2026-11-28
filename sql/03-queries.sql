-- sql/03-queries.sql

SET client_encoding TO 'UTF8';

-- (a) Lấy họ tên thành viên và tên khoá học của các phiếu có trạng thái 'confirmed', sắp xếp theo họ tên thành viên
SELECT
    m.full_name,
    c.title AS course_title
FROM registrations r
INNER JOIN members m ON m.id = r.member_id
INNER JOIN courses c ON c.id = r.course_id
WHERE r.status = 'confirmed'
ORDER BY m.full_name ASC, c.title ASC;

-- (b) Thống kê số phiếu đăng ký của từng khoá học, kể cả khoá học chưa có phiếu nào (dùng LEFT JOIN để không làm mất các khoá học chưa có bản ghi bên registrations)
SELECT
    c.id AS course_id,
    c.title,
    COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id ASC;

-- (c) Liệt kê các thành viên chưa đăng ký bất kỳ khoá học nào
SELECT
    m.id,
    m.full_name,
    m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL
ORDER BY m.id ASC;
