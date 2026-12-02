-- schema.sql : the portfolio database. Run it ONCE in the Supabase SQL Editor.
-- Three tables: course (1) -> (many) project (1) -> (many) project_image.
-- Every constraint is named, so the application can tell WHICH rule was broken.

CREATE SCHEMA IF NOT EXISTS portfolio;

-- COURSE ---------------------------------------------------------------
CREATE TABLE portfolio.course (
    course_id   BIGINT       GENERATED ALWAYS AS IDENTITY,
    code        VARCHAR(20)  NOT NULL,
    title       VARCHAR(100) NOT NULL,
    description VARCHAR(500),
    school_year VARCHAR(9)   NOT NULL,
    semester    SMALLINT     NOT NULL,
    CONSTRAINT pk_course             PRIMARY KEY (course_id),
    CONSTRAINT uq_course_code        UNIQUE (code),
    CONSTRAINT ck_course_code_format CHECK (code ~ '^[A-Z]{2,8}[ -]?[0-9]{1,3}[A-Z]?$'),
    CONSTRAINT ck_course_school_year CHECK (school_year ~ '^[0-9]{4}-[0-9]{4}$'),
    CONSTRAINT ck_course_semester    CHECK (semester BETWEEN 1 AND 3)
);

-- PROJECT --------------------------------------------------------------
-- ON DELETE RESTRICT: a course that still has projects is never deleted.
CREATE TABLE portfolio.project (
    project_id   BIGINT       GENERATED ALWAYS AS IDENTITY,
    course_id    BIGINT       NOT NULL,
    title        VARCHAR(120) NOT NULL,
    summary      VARCHAR(600),
    tools        VARCHAR(150),
    completed_on DATE,
    video_url    VARCHAR(200),
    CONSTRAINT pk_project              PRIMARY KEY (project_id),
    CONSTRAINT fk_project_course       FOREIGN KEY (course_id)
                                       REFERENCES portfolio.course (course_id) ON DELETE RESTRICT,
    CONSTRAINT uq_project_course_title UNIQUE (course_id, title),
    CONSTRAINT ck_project_title_len    CHECK (char_length(btrim(title)) >= 3),
    CONSTRAINT ck_project_video_url    CHECK (video_url IS NULL OR video_url ~
        '^https?://(www[.])?(youtube[.]com/(watch[?]v=|shorts/)|youtu[.]be/)[A-Za-z0-9_-]{11}([&?#/].*)?)
);

-- PROJECT_IMAGE: one project can have many images.
-- Images are stored in Supabase Storage (or another public image host); PostgreSQL stores public URLs.
-- External public image URLs are also supported.
CREATE TABLE portfolio.project_image (
    image_id   BIGINT       GENERATED ALWAYS AS IDENTITY,
    project_id BIGINT       NOT NULL,
    image_url  VARCHAR(300) NOT NULL,
    sort_order SMALLINT     NOT NULL DEFAULT 0,
    CONSTRAINT pk_project_image       PRIMARY KEY (image_id),
    CONSTRAINT fk_image_project       FOREIGN KEY (project_id)
                                      REFERENCES portfolio.project (project_id) ON DELETE CASCADE,
    CONSTRAINT uq_image_project_url   UNIQUE (project_id, image_url),
    CONSTRAINT ck_image_url CHECK (
        image_url ~* '^(/uploads/projects/[a-f0-9]{32}[.](jpe?g|png|gif|webp)|https?://[^[:space:]]+[.](jpe?g|png|gif|webp|svg)([?][^[:space:]]*)?)
    ),
    CONSTRAINT ck_image_sort_order CHECK (sort_order >= 0)
);

CREATE INDEX ix_project_course ON portfolio.project (course_id);
CREATE INDEX ix_image_project  ON portfolio.project_image (project_id);
)
);

-- PROJECT_IMAGE: one project can have many images.
-- Local images are stored under wwwroot/uploads/projects; the database stores their URL path.
-- External public image URLs are also supported.
CREATE TABLE portfolio.project_image (
    image_id   BIGINT       GENERATED ALWAYS AS IDENTITY,
    project_id BIGINT       NOT NULL,
    image_url  VARCHAR(300) NOT NULL,
    sort_order SMALLINT     NOT NULL DEFAULT 0,
    CONSTRAINT pk_project_image       PRIMARY KEY (image_id),
    CONSTRAINT fk_image_project       FOREIGN KEY (project_id)
                                      REFERENCES portfolio.project (project_id) ON DELETE CASCADE,
    CONSTRAINT uq_image_project_url   UNIQUE (project_id, image_url),
    CONSTRAINT ck_image_url CHECK (
        image_url ~* '^(/uploads/projects/[a-f0-9]{32}\\.(jpe?g|png|gif|webp)|https?://[^[:space:]]+\\.(jpe?g|png|gif|webp|svg)(\\?[^[:space:]]*)?)$'
    ),
    CONSTRAINT ck_image_sort_order CHECK (sort_order >= 0)
);

CREATE INDEX ix_project_course ON portfolio.project (course_id);
CREATE INDEX ix_image_project  ON portfolio.project_image (project_id);

    ),
    CONSTRAINT ck_image_sort_order CHECK (sort_order >= 0)
);

CREATE INDEX ix_project_course ON portfolio.project (course_id);
CREATE INDEX ix_image_project  ON portfolio.project_image (project_id);
)
);

-- PROJECT_IMAGE: one project can have many images.
-- Local images are stored under wwwroot/uploads/projects; the database stores their URL path.
-- External public image URLs are also supported.
CREATE TABLE portfolio.project_image (
    image_id   BIGINT       GENERATED ALWAYS AS IDENTITY,
    project_id BIGINT       NOT NULL,
    image_url  VARCHAR(300) NOT NULL,
    sort_order SMALLINT     NOT NULL DEFAULT 0,
    CONSTRAINT pk_project_image       PRIMARY KEY (image_id),
    CONSTRAINT fk_image_project       FOREIGN KEY (project_id)
                                      REFERENCES portfolio.project (project_id) ON DELETE CASCADE,
    CONSTRAINT uq_image_project_url   UNIQUE (project_id, image_url),
    CONSTRAINT ck_image_url CHECK (
        image_url ~* '^(/uploads/projects/[a-f0-9]{32}\\.(jpe?g|png|gif|webp)|https?://[^[:space:]]+\\.(jpe?g|png|gif|webp|svg)(\\?[^[:space:]]*)?)$'
    ),
    CONSTRAINT ck_image_sort_order CHECK (sort_order >= 0)
);

CREATE INDEX ix_project_course ON portfolio.project (course_id);
CREATE INDEX ix_image_project  ON portfolio.project_image (project_id);
