using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Every SQL statement about courses lives in this one class.
public class CourseRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public CourseRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // Copies the current row into a Course. Positions 0 to 5 match the SELECT of GetAllAsync and GetByIdAsync.
    private static Course ReadCourse(NpgsqlDataReader reader)
    {
        return new Course
        {
            CourseId    = reader.GetInt64(0),
            Code        = reader.GetString(1),
            Title       = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            SchoolYear  = reader.GetString(4),
            Semester    = reader.GetInt16(5)
        };
    }

    // READ: every course with how many projects it has. LEFT JOIN keeps courses that have none (count 0).
    // search is optional: it looks in the code and the title.
    public async Task<List<Course>> GetAllAsync(string search = "")
    {
        const string sql =
            "SELECT c.course_id, c.code, c.title, c.description, c.school_year, c.semester, COUNT(p.project_id) " +
            "FROM portfolio.course c " +
            "LEFT JOIN portfolio.project p ON p.course_id = c.course_id " +
            "WHERE @search = '' OR c.code ILIKE '%' || @search || '%' OR c.title ILIKE '%' || @search || '%' " +
            "GROUP BY c.course_id " +
            "ORDER BY c.school_year DESC, c.semester, c.code;";

        var courses = new List<Course>();
        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("search", search);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var course = ReadCourse(reader);
            course.ProjectCount = reader.GetInt64(6);
            courses.Add(course);
        }
        return courses;
    }

    // READ: one course, or null when there is no such id (the controller then answers 404).
    public async Task<Course?> GetByIdAsync(long id)
    {
        const string sql =
            "SELECT course_id, code, title, description, school_year, semester " +
            "FROM portfolio.course WHERE course_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCourse(reader) : null;
    }

    // CREATE
    public async Task AddAsync(Course course)
    {
        const string sql =
            "INSERT INTO portfolio.course (code, title, description, school_year, semester) " +
            "VALUES (@code, @title, @description, @school_year, @semester);";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("code", course.Code.Trim());
        command.Parameters.AddWithValue("title", course.Title.Trim());
        command.Parameters.AddWithValue("description", (object?)course.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("school_year", course.SchoolYear.Trim());
        command.Parameters.AddWithValue("semester", course.Semester);
        await command.ExecuteNonQueryAsync();
    }

    // UPDATE
    public async Task UpdateAsync(Course course)
    {
        const string sql =
            "UPDATE portfolio.course " +
            "SET code = @code, title = @title, description = @description, school_year = @school_year, semester = @semester " +
            "WHERE course_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("code", course.Code.Trim());
        command.Parameters.AddWithValue("title", course.Title.Trim());
        command.Parameters.AddWithValue("description", (object?)course.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("school_year", course.SchoolYear.Trim());
        command.Parameters.AddWithValue("semester", course.Semester);
        command.Parameters.AddWithValue("id", course.CourseId);
        await command.ExecuteNonQueryAsync();
    }

    // DELETE: refused by the database (23503) when the course still has projects.
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.course WHERE course_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }
}
