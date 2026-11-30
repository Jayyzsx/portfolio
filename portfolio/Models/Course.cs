using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// One Course object holds one row of portfolio.course.
public class Course
{
    public long CourseId { get; set; }                  // course_id    BIGINT, the primary key

    [Required(ErrorMessage = "Enter the course code.")]
    [StringLength(20, ErrorMessage = "The code can be at most 20 characters.")]
    [RegularExpression(@"^[A-Z]{2,8}[ -]?[0-9]{1,3}[A-Z]?$",
        ErrorMessage = "Use capital letters then digits, such as DBMWEB1 or IT 101.")]
    public string Code { get; set; } = "";              // code         VARCHAR(20) NOT NULL, UNIQUE

    [Required(ErrorMessage = "Enter the course title.")]
    [StringLength(100, ErrorMessage = "The title can be at most 100 characters.")]
    public string Title { get; set; } = "";             // title        VARCHAR(100) NOT NULL

    [StringLength(500, ErrorMessage = "The description can be at most 500 characters.")]
    public string? Description { get; set; }            // description  VARCHAR(500), may be NULL

    [Required(ErrorMessage = "Enter the school year, such as 2026-2027.")]
    [RegularExpression(@"^[0-9]{4}-[0-9]{4}$", ErrorMessage = "Write the school year as 2026-2027.")]
    public string SchoolYear { get; set; } = "";        // school_year  VARCHAR(9) NOT NULL

    [Range(1, 3, ErrorMessage = "The semester is 1, 2 or 3 (3 = summer).")]
    public short Semester { get; set; } = 1;            // semester     SMALLINT NOT NULL, 1 to 3

    public long ProjectCount { get; set; }              // filled only by the course list; never saved
}
