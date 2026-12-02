using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Every SQL statement about projects lives in this one class.
public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<ProjectRepository> _logger;

    public ProjectRepository(NpgsqlDataSource dataSource, ILogger<ProjectRepository> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    // The SELECT every project page uses: a project, its course, its first image and how many images it has.
    // Positions 0 to 10 match ReadProject.
    private const string BaseSelect =
        "SELECT p.project_id, p.course_id, p.title, p.summary, p.tools, p.completed_on, p.video_url, " +
        "       c.code, c.title, " +
        "       image_info.cover_url, image_info.image_count " +
        "FROM portfolio.project p " +
        "JOIN portfolio.course c ON c.course_id = p.course_id " +
        "LEFT JOIN LATERAL ( " +
        "    SELECT " +
        "        (SELECT i.image_url FROM portfolio.project_image i " +
        "         WHERE i.project_id = p.project_id ORDER BY i.sort_order, i.image_id LIMIT 1) AS cover_url, " +
        "        COUNT(*) AS image_count " +
        "    FROM portfolio.project_image i WHERE i.project_id = p.project_id " +
        ") image_info ON TRUE ";

    // Copies the current row into a Project.
    private static Project ReadProject(NpgsqlDataReader reader)
    {
        return new Project
        {
            ProjectId   = reader.GetInt64(0),
            CourseId    = reader.GetInt64(1),
            Title       = reader.GetString(2),
            Summary     = reader.IsDBNull(3) ? null : reader.GetString(3),
            Tools       = reader.IsDBNull(4) ? null : reader.GetString(4),
            CompletedOn = reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
            VideoUrl    = reader.IsDBNull(6) ? null : reader.GetString(6),
            CourseCode  = reader.GetString(7),
            CourseTitle = reader.GetString(8),
            CoverUrl    = reader.IsDBNull(9) ? null : reader.GetString(9),
            ImageCount  = reader.GetInt64(10)
        };
    }

    // An empty box is stored as NULL, not as an empty string.
    private static object OrNull(string? text) =>
        string.IsNullOrWhiteSpace(text) ? DBNull.Value : text.Trim();

    // READ: every project, newest first.
    public async Task<List<Project>> GetAllAsync()
    {
        const string sql = BaseSelect + "ORDER BY p.completed_on DESC NULLS LAST, p.project_id DESC;";

        var projects = new List<Project>();
        await using var command = _dataSource.CreateCommand(sql);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            projects.Add(ReadProject(reader));
        }
        return projects;
    }

    // READ: the projects of one course.
    public async Task<List<Project>> GetByCourseAsync(long courseId)
    {
        const string sql = BaseSelect + "WHERE p.course_id = @course_id ORDER BY p.completed_on DESC NULLS LAST, p.project_id DESC;";

        // Retry once if a pooled connection is interrupted while PostgreSQL is returning rows.
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            NpgsqlConnection? connection = null;
            try
            {
                connection = await _dataSource.OpenConnectionAsync();
                await using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("course_id", courseId);

                var projects = new List<Project>();
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    projects.Add(ReadProject(reader));
                }
                return projects;
            }
            catch (Exception ex) when (attempt < 3 && IsTransientReadFailure(ex))
            {
                _logger.LogWarning(ex,
                    "Transient PostgreSQL read failure while loading projects for course {CourseId}. Clearing the pooled connection and retrying once.",
                    courseId);

                if (connection is not null)
                {
                    NpgsqlConnection.ClearPool(connection);
                }

                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt));
            }
            finally
            {
                if (connection is not null)
                {
                    await connection.DisposeAsync();
                }
            }
        }

        throw new InvalidOperationException(
            $"Unable to load projects for course {courseId} after retrying transient database read failures.");
    }

    private static bool IsTransientReadFailure(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is TimeoutException || current is NpgsqlException { IsTransient: true })
            {
                return true;
            }
        }

        return false;
    }

    // READ: one project, or null when there is no such id.
    public async Task<Project?> GetByIdAsync(long id)
    {
        const string sql = BaseSelect + "WHERE p.project_id = @id;";

        // Supabase's Transaction Pooler can occasionally hand out a pooled
        // connection whose stream has already timed out. Retry transient reads
        // with a fresh connection instead of failing the project details page.
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            NpgsqlConnection? connection = null;
            try
            {
                connection = await _dataSource.OpenConnectionAsync();
                await using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("id", id);

                await using var reader = await command.ExecuteReaderAsync();
                return await reader.ReadAsync() ? ReadProject(reader) : null;
            }
            catch (Exception ex) when (IsTransientReadFailure(ex))
            {
                if (connection is not null)
                {
                    NpgsqlConnection.ClearPool(connection);
                }

                if (attempt == 3)
                {
                    _logger.LogError(ex,
                        "Unable to load project {ProjectId} after {AttemptCount} transient database read attempts.",
                        id, attempt);
                    throw new InvalidOperationException(
                        $"Unable to load project {id} because the database connection repeatedly timed out.", ex);
                }

                _logger.LogWarning(ex,
                    "Transient PostgreSQL read failure while loading project {ProjectId}. Clearing the pooled connection and retrying (attempt {Attempt}/{MaxAttempts}).",
                    id, attempt, 3);

                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt));
            }
            finally
            {
                if (connection is not null)
                {
                    await connection.DisposeAsync();
                }
            }
        }

        throw new InvalidOperationException($"Unable to load project {id}.");
    }

    // Inserts the images on the connection and transaction it is given, so they join that transaction.
    private static async Task InsertImagesAsync(NpgsqlConnection connection, NpgsqlTransaction transaction,
                                                long projectId, IReadOnlyList<string> imageUrls)
    {
        for (int i = 0; i < imageUrls.Count; i++)
        {
            await using var insert = new NpgsqlCommand(
                "INSERT INTO portfolio.project_image (project_id, image_url, sort_order) " +
                "VALUES (@project_id, @image_url, @sort_order);", connection, transaction);
            insert.Parameters.AddWithValue("project_id", projectId);
            insert.Parameters.AddWithValue("image_url", imageUrls[i]);
            insert.Parameters.AddWithValue("sort_order", (short)i);
            await insert.ExecuteNonQueryAsync();
        }
    }

    // If the connection already died, the rollback itself fails. Swallow that so the ORIGINAL error
    // (for example the timeout) reaches the caller instead of an ObjectDisposedException.
    private static async Task TryRollbackAsync(NpgsqlTransaction transaction)
    {
        try { await transaction.RollbackAsync(); }
        catch { /* the server discards an uncommitted transaction when the connection is lost */ }
    }

    // CREATE: the project and ALL its images, in ONE transaction.
    // If any statement fails (for example the same URL twice), the transaction is rolled back: nothing is saved.
    public async Task<long> AddWithImagesAsync(Project project, IReadOnlyList<string> imageUrls)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            long projectId;
            await using (var insert = new NpgsqlCommand(
                "INSERT INTO portfolio.project (course_id, title, summary, tools, completed_on, video_url) " +
                "VALUES (@course_id, @title, @summary, @tools, @completed_on, @video_url) RETURNING project_id;",
                connection, transaction))
            {
                insert.Parameters.AddWithValue("course_id", project.CourseId);
                insert.Parameters.AddWithValue("title", project.Title.Trim());
                insert.Parameters.AddWithValue("summary", OrNull(project.Summary));
                insert.Parameters.AddWithValue("tools", OrNull(project.Tools));
                insert.Parameters.AddWithValue("completed_on", (object?)project.CompletedOn ?? DBNull.Value);
                insert.Parameters.AddWithValue("video_url", OrNull(project.VideoUrl));
                projectId = Convert.ToInt64(await insert.ExecuteScalarAsync());
            }

            await InsertImagesAsync(connection, transaction, projectId, imageUrls);

            await transaction.CommitAsync();
            return projectId;
        }
        catch
        {
            await TryRollbackAsync(transaction);   // undo the project too
            throw;                                 // the controller shows the original message
        }
    }

    // UPDATE: the project and its image list, in ONE transaction.
    // The old images are removed and the new list inserted; if anything fails, the old images stay.
    public async Task UpdateWithImagesAsync(Project project, IReadOnlyList<string> imageUrls)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            await using (var update = new NpgsqlCommand(
                "UPDATE portfolio.project " +
                "SET course_id = @course_id, title = @title, summary = @summary, tools = @tools, " +
                "    completed_on = @completed_on, video_url = @video_url " +
                "WHERE project_id = @id;", connection, transaction))
            {
                update.Parameters.AddWithValue("course_id", project.CourseId);
                update.Parameters.AddWithValue("title", project.Title.Trim());
                update.Parameters.AddWithValue("summary", OrNull(project.Summary));
                update.Parameters.AddWithValue("tools", OrNull(project.Tools));
                update.Parameters.AddWithValue("completed_on", (object?)project.CompletedOn ?? DBNull.Value);
                update.Parameters.AddWithValue("video_url", OrNull(project.VideoUrl));
                update.Parameters.AddWithValue("id", project.ProjectId);
                await update.ExecuteNonQueryAsync();
            }

            await using (var clear = new NpgsqlCommand(
                "DELETE FROM portfolio.project_image WHERE project_id = @id;", connection, transaction))
            {
                clear.Parameters.AddWithValue("id", project.ProjectId);
                await clear.ExecuteNonQueryAsync();
            }

            await InsertImagesAsync(connection, transaction, project.ProjectId, imageUrls);

            await transaction.CommitAsync();
        }
        catch
        {
            await TryRollbackAsync(transaction);
            throw;
        }
    }

    // DELETE: the images go with the project (ON DELETE CASCADE).
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project WHERE project_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }
}
