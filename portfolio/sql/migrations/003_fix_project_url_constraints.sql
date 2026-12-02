-- Run once in Supabase SQL Editor if the database was created with an older schema.sql.
-- These expressions use [.] and [?] so SQL string escaping cannot change regex meaning.

ALTER TABLE portfolio.project
    DROP CONSTRAINT IF EXISTS ck_project_video_url;

ALTER TABLE portfolio.project
    ADD CONSTRAINT ck_project_video_url CHECK (
        video_url IS NULL OR video_url ~
        '^https?://(www[.])?(youtube[.]com/(watch[?]v=|shorts/)|youtu[.]be/)[A-Za-z0-9_-]{11}([&?#/].*)?$'
    );

ALTER TABLE portfolio.project_image
    DROP CONSTRAINT IF EXISTS ck_image_url;

ALTER TABLE portfolio.project_image
    ADD CONSTRAINT ck_image_url CHECK (
        image_url ~* '^(/uploads/projects/[a-f0-9]{32}[.](jpe?g|png|gif|webp)|https?://[^[:space:]]+[.](jpe?g|png|gif|webp|svg)([?][^[:space:]]*)?)$'
    );
