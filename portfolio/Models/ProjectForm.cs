using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// What the project form sends. It is not a table row: it holds a project AND its image URLs,
// one per line, so it is its own small class (like BorrowForm in Activity 11).
public class ProjectForm
{
    public long ProjectId { get; set; }                 // 0 on the Add form

    [Required(ErrorMessage = "Choose a course.")]
    public long? CourseId { get; set; }

    [Required(ErrorMessage = "Enter the project title.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "The title must be from 3 to 120 characters.")]
    public string Title { get; set; } = "";

    [StringLength(600, ErrorMessage = "The summary can be at most 600 characters.")]
    public string? Summary { get; set; }

    [StringLength(150, ErrorMessage = "The tools can be at most 150 characters.")]
    public string? Tools { get; set; }

    public DateOnly? CompletedOn { get; set; }

    [StringLength(200, ErrorMessage = "The link can be at most 200 characters.")]
    [RegularExpression(@"^https?://(www\.)?(youtube\.com/(watch\?v=|shorts/)|youtu\.be/)[A-Za-z0-9_-]{11}([&?#/].*)?$",
        ErrorMessage = "Paste a YouTube link, such as https://www.youtube.com/watch?v=aqz-KE-bpKQ.")]
    public string? VideoUrl { get; set; }

    // Existing public image URLs, one per line, plus files uploaded to Supabase Storage.
    public string? ImageUrlsText { get; set; }

    // Uploaded files are saved in the configured Supabase Storage bucket; their public URLs
    // are stored in portfolio.project_image. File bytes are not stored in PostgreSQL.
    public List<IFormFile> ImageFiles { get; set; } = new();
}
