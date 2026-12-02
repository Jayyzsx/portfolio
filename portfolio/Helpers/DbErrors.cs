using Microsoft.AspNetCore.Mvc.ModelBinding;
using Npgsql;

namespace portfolio.Helpers;

// Turns a refusal from PostgreSQL into a message on the page.
// Every constraint in schema.sql has a name, so we can say WHICH rule was broken.
public static class DbErrors
{
    // The three refusals the application understands.
    public static bool IsKnown(PostgresException ex) =>
        ex.SqlState == PostgresErrorCodes.UniqueViolation
        || ex.SqlState == PostgresErrorCodes.ForeignKeyViolation
        || ex.SqlState == PostgresErrorCodes.CheckViolation;

    // Adds the message to ModelState. imageField is the name of the image box on that form.
    public static void Add(ModelStateDictionary modelState, PostgresException ex, string imageField = "ImageUrlsText")
    {
        (string field, string message) = ex.SqlState switch
        {
            // 23505 : a UNIQUE value would appear twice
            PostgresErrorCodes.UniqueViolation => ex.ConstraintName switch
            {
                "uq_course_code"        => ("Code",  "Another course already uses this code."),
                "uq_project_course_title" => ("Title", "This course already has a project with that title."),
                "uq_image_project_url"  => (imageField, "The same image URL appears more than once. Nothing was saved."),
                _                       => ("",      "That value is already used. Nothing was saved.")
            },

            // 23503 : a foreign key would be broken
            PostgresErrorCodes.ForeignKeyViolation => ex.ConstraintName switch
            {
                "fk_project_course" => ("CourseId", "That course no longer exists, or it still has projects."),
                "fk_image_project"  => ("",         "That project no longer exists. Nothing was saved."),
                _                   => ("",         "A related record is missing or still in use. Nothing was saved.")
            },

            // 23514 : a CHECK rule is broken
            PostgresErrorCodes.CheckViolation => ex.ConstraintName switch
            {
                "ck_course_code_format" => ("Code",       "The code must be capital letters then digits, such as DBMWEB1."),
                "ck_course_school_year" => ("SchoolYear", "The school year must look like 2026-2027."),
                "ck_course_semester"    => ("Semester",   "The semester must be 1, 2 or 3."),
                "ck_project_title_len"  => ("Title",      "The title must have at least 3 characters."),
                "ck_project_video_url"  => ("VideoUrl",   "The video link must be a YouTube link."),
                "ck_image_url"          => (imageField,   "An image URL is not a valid public or stored project image link."),
                "ck_image_sort_order"   => ("",           "The image order cannot be negative."),
                _                       => ("",           "A rule of the database was broken. Nothing was saved.")
            },

            _ => ("", "The database refused the change. Nothing was saved.")
        };

        modelState.AddModelError(field, message);
    }
}
