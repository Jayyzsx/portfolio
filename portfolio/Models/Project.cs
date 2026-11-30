namespace portfolio.Models;

// One Project object holds one row of portfolio.project, joined with a little more for display.
// It is only read from the database. The forms use ProjectForm instead.
public class Project
{
    public long ProjectId { get; set; }
    public long CourseId { get; set; }
    public string Title { get; set; } = "";
    public string? Summary { get; set; }
    public string? Tools { get; set; }
    public DateOnly? CompletedOn { get; set; }
    public string? VideoUrl { get; set; }

    // Not columns of project: they come from a JOIN or a subquery.
    public string CourseCode { get; set; } = "";
    public string CourseTitle { get; set; } = "";
    public string? CoverUrl { get; set; }               // the first image of the project, if any
    public long ImageCount { get; set; }
}
