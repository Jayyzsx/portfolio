using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

// Every SQL statement about single images lives in this class.
// (Adding or replacing MANY images together with a project is in ProjectRepository: it needs one transaction.)
public class ProjectImageRepository
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<ProjectImageRepository> _logger;

    public ProjectImageRepository(NpgsqlDataSource dataSource, ILogger<ProjectImageRepository> logger)
    {
        _dataSource = dataSource;
        _logger = logger;
    }

    private static ProjectImage ReadImage(NpgsqlDataReader reader)
    {
        return new ProjectImage
        {
            ImageId   = reader.GetInt64(0),
            ProjectId = reader.GetInt64(1),
            ImageUrl  = reader.GetString(2),
            SortOrder = reader.GetInt16(3)
        };
    }

    // READ: the images of one project, in their order.
    public async Task<List<ProjectImage>> GetByProjectAsync(long projectId)
    {
        const string sql =
            "SELECT image_id, project_id, image_url, sort_order " +
            "FROM portfolio.project_image WHERE project_id = @project_id " +
            "ORDER BY sort_order, image_id;";

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            NpgsqlConnection? connection = null;
            try
            {
                connection = await _dataSource.OpenConnectionAsync();
                await using var command = new NpgsqlCommand(sql, connection);
                command.Parameters.AddWithValue("project_id", projectId);

                var images = new List<ProjectImage>();
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    images.Add(ReadImage(reader));
                }

                return images;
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
                        "Unable to load images for project {ProjectId} after {AttemptCount} transient database read attempts.",
                        projectId, attempt);
                    throw new InvalidOperationException(
                        $"Unable to load images for project {projectId} because the database connection repeatedly timed out.", ex);
                }

                _logger.LogWarning(ex,
                    "Transient PostgreSQL read failure while loading images for project {ProjectId}. Retrying (attempt {Attempt}/{MaxAttempts}).",
                    projectId, attempt, 3);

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

        throw new InvalidOperationException($"Unable to load images for project {projectId}.");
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

    // READ: one image, or null.
    public async Task<ProjectImage?> GetByIdAsync(long id)
    {
        const string sql =
            "SELECT image_id, project_id, image_url, sort_order " +
            "FROM portfolio.project_image WHERE image_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadImage(reader) : null;
    }

    // CREATE
    public async Task AddAsync(ProjectImage image)
    {
        const string sql =
            "INSERT INTO portfolio.project_image (project_id, image_url, sort_order) " +
            "VALUES (@project_id, @image_url, @sort_order);";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("project_id", image.ProjectId);
        command.Parameters.AddWithValue("image_url", image.ImageUrl.Trim());
        command.Parameters.AddWithValue("sort_order", image.SortOrder);
        await command.ExecuteNonQueryAsync();
    }

    // UPDATE
    public async Task UpdateAsync(ProjectImage image)
    {
        const string sql =
            "UPDATE portfolio.project_image SET image_url = @image_url, sort_order = @sort_order " +
            "WHERE image_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("image_url", image.ImageUrl.Trim());
        command.Parameters.AddWithValue("sort_order", image.SortOrder);
        command.Parameters.AddWithValue("id", image.ImageId);
        await command.ExecuteNonQueryAsync();
    }

    // DELETE
    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project_image WHERE image_id = @id;";

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("id", id);
        await command.ExecuteNonQueryAsync();
    }
}
