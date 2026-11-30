using System.ComponentModel.DataAnnotations;

namespace portfolio.Models;

// What the sign-in form sends.
public class LoginForm
{
    [Required(ErrorMessage = "Enter the user name.")]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Enter the password.")]
    public string Password { get; set; } = "";
}
