using System.ComponentModel.DataAnnotations;
using portfolio.Helpers;

namespace portfolio.Models;

// One ProjectImage object holds one row of portfolio.project_image.
public class ProjectImage
{
    public long ImageId { get; set; }
    public long ProjectId { get; set; }

    [Required(ErrorMessage = "Paste the image URL.")]
    [StringLength(300, ErrorMessage = "The URL can be at most 300 characters.")]
    [RegularExpression(ImageUrlRules.Pattern,
        ErrorMessage = "Enter a public image URL that starts with http(s):// and ends in .jpg, .png, .gif, .webp or .svg.")]
    public string ImageUrl { get; set; } = "";

    [Range(0, 1000, ErrorMessage = "The order is a number from 0 to 1000.")]
    public short SortOrder { get; set; }
}
