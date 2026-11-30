using Microsoft.AspNetCore.Mvc;
using portfolio.Models;

namespace portfolio.Controllers;

// Answers "/", and the friendly error pages.
public class HomeController : Controller
{
    // GET / : the welcome page.
    public IActionResult Index()
    {
        return View();
    }

    // Anything unexpected lands here (Program.cs: UseExceptionHandler).
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View("Error", new ErrorViewModel());
    }

    // 404 and other status codes land here (named Status because Controller already has a StatusCode method) (Program.cs: UseStatusCodePagesWithReExecute).
    public IActionResult Status(int code)
    {
        var model = code == 404
            ? new ErrorViewModel
            {
                Code = 404,
                Title = "Page not found",
                Message = "That course, project or image does not exist. It may have been deleted, or the address is wrong."
            }
            : new ErrorViewModel
            {
                Code = code,
                Title = "Something went wrong",
                Message = "The request could not be completed."
            };
        return View("Error", model);
    }
}
