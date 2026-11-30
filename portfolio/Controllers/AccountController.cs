using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using portfolio.Models;

namespace portfolio.Controllers;

// EXTRA CREDIT: signing in to the editor side.
// The user name and password are NOT in the repository: they come from user secrets
// (Editor:Username and Editor:Password), so nobody who reads the code can learn them.
public class AccountController : Controller
{
    private readonly IConfiguration _config;

    public AccountController(IConfiguration config)
    {
        _config = config;
    }

    // GET /Account/Login
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginForm());
    }

    // POST /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var expectedUser = _config["Editor:Username"] ?? "editor";
        var expectedPassword = _config["Editor:Password"];

        if (string.IsNullOrEmpty(expectedPassword))
        {
            ModelState.AddModelError("", "No editor password has been set on this computer (see GUIDE.md, step 3).");
            return View(form);
        }

        // Compare both values without revealing which one was wrong.
        bool ok = SameText(form.Username, expectedUser) & SameText(form.Password, expectedPassword);
        if (!ok)
        {
            ModelState.AddModelError("", "The user name or the password is wrong.");
            return View(form);
        }

        var identity = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, expectedUser) },
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Courses", new { area = "Editor" });
    }

    // POST /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // Compares two texts in fixed time, by comparing their SHA-256 hashes.
    private static bool SameText(string a, string b)
    {
        var hashA = SHA256.HashData(Encoding.UTF8.GetBytes(a));
        var hashB = SHA256.HashData(Encoding.UTF8.GetBytes(b));
        return CryptographicOperations.FixedTimeEquals(hashA, hashB);
    }
}
