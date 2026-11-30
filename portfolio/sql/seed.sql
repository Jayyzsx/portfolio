-- seed.sql : sample data. Run AFTER schema.sql, once.
-- >>> Replace these sample courses, projects and URLs with YOUR real ones before presenting. <<<
-- Images: upload to a PUBLIC Supabase Storage bucket and paste the public URL.

INSERT INTO portfolio.course (code, title, description, school_year, semester) VALUES
 ('DBMWEB1', 'Database Management and Web Systems', 'Relational design, SQL, and ASP.NET Core MVC with PostgreSQL.', '2026-2027', 1),
 ('PROG1',   'Computer Programming 1',              'Programming fundamentals: variables, decisions, loops and methods.', '2026-2027', 1),
 ('ITC101',  'Introduction to Computing',           'How computers work, number systems, and basic web pages.',          '2026-2027', 1);

INSERT INTO portfolio.project (course_id, title, summary, tools, completed_on, video_url) VALUES
 ((SELECT course_id FROM portfolio.course WHERE code = 'DBMWEB1'),
  'Yggdrasil Book Lending',
  'A library system: books, members, and loans with borrowing in a database transaction.',
  'ASP.NET Core MVC, PostgreSQL, Supabase, Bootstrap', DATE '2026-11-20',
  'https://www.youtube.com/watch?v=aqz-KE-bpKQ'),
 ((SELECT course_id FROM portfolio.course WHERE code = 'PROG1'),
  'Grade Calculator',
  'A console program that computes a student''s average and remark.',
  'C#', DATE '2026-10-05', NULL),
 ((SELECT course_id FROM portfolio.course WHERE code = 'ITC101'),
  'Personal Web Page',
  'A one-page HTML and CSS introduction about myself.',
  'HTML, CSS', DATE '2026-09-15', NULL);

INSERT INTO portfolio.project_image (project_id, image_url, sort_order) VALUES
 ((SELECT project_id FROM portfolio.project WHERE title = 'Yggdrasil Book Lending'), 'https://picsum.photos/id/24/900/500.jpg', 0),
 ((SELECT project_id FROM portfolio.project WHERE title = 'Yggdrasil Book Lending'), 'https://picsum.photos/id/42/900/500.jpg', 1),
 ((SELECT project_id FROM portfolio.project WHERE title = 'Grade Calculator'),       'https://picsum.photos/id/180/900/500.jpg', 0),
 ((SELECT project_id FROM portfolio.project WHERE title = 'Personal Web Page'),      'https://picsum.photos/id/119/900/500.jpg', 0);

-- Check:  SELECT c.code, p.title, COUNT(i.image_id) AS images
--         FROM portfolio.course c
--         LEFT JOIN portfolio.project p ON p.course_id = c.course_id
--         LEFT JOIN portfolio.project_image i ON i.project_id = p.project_id
--         GROUP BY c.code, p.title ORDER BY c.code;
