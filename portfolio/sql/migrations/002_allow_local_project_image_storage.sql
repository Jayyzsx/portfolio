-- Run this once against an EXISTING portfolio database before using local project image uploads.
-- The project image table now accepts both external image URLs and app-managed local file paths.
ALTER TABLE portfolio.project_image
    DROP CONSTRAINT IF EXISTS ck_image_url;

ALTER TABLE portfolio.project_image
    ADD CONSTRAINT ck_image_url CHECK (
        image_url ~* '^(/uploads/projects/[a-f0-9]{32}\.(jpe?g|png|gif|webp)|https?://[^[:space:]]+\.(jpe?g|png|gif|webp|svg)(\?[^[:space:]]*)?)$'
    );
