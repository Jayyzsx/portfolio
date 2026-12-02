using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using portfolio.Data;
using portfolio.Helpers;
using portfolio.Models;
using portfolio.Services;

namespace portfolio.Areas.Editor.Controllers;

// EDITOR side: add, edit and delete projects. A project and its image URLs are saved TOGETHER,
// in one transaction (ProjectRepository.AddWithImagesAsync and UpdateWithImagesAsync).
public class ProjectsController : EditorController
{
    private readonly ProjectRepository _projects;
    private readonly ProjectImageRepository _images;
    private readonly CourseRepository _courses;
    private readonly SupabaseStorageService _storage;

    private const long MaxImageBytes = 8 * 1024 * 1024;
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

    public ProjectsController(ProjectRepository projects, ProjectImageRepository images,
        CourseRepository courses, SupabaseStorageService storage)
    {
        _projects = projects;
        _images = images;
        _courses = courses;
        _storage = storage;
    }

    // Upload project image files to the configured Supabase Storage bucket.
    private async Task<List<string>> SaveUploadedImagesAsync(ProjectForm form)
    {
        var savedUrls = new List<string>();
        if (form.ImageFiles == null || form.ImageFiles.Count == 0) return savedUrls;

        if (form.ImageFiles.Count > 10)
        {
            ModelState.AddModelError(nameof(ProjectForm.ImageFiles), "Upload at most 10 images at a time.");
            return savedUrls;
        }

        foreach (var file in form.ImageFiles.Where(x => x.Length > 0))
        {
            var extension = Path.GetExtension(file.FileName);
            if (!AllowedImageExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(ProjectForm.ImageFiles),
                    $"{file.FileName}: use JPG, PNG, GIF or WebP images.");
                continue;
            }
            if (file.Length > MaxImageBytes)
            {
                ModelState.AddModelError(nameof(ProjectForm.ImageFiles),
                    $"{file.FileName}: each image must be 8 MB or smaller.");
                continue;
            }

            try
            {
                savedUrls.Add(await _storage.UploadAsync(form.ProjectId > 0 ? form.ProjectId : null, file, HttpContext.RequestAborted));
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
            {
                // Clean up files uploaded earlier in this same request before showing the error.
                await RemoveStoredImagesAsync(savedUrls);
                savedUrls.Clear();
                var message = $"Supabase Storage could not upload {file.FileName}. Check the bucket and storage credentials.";
                // While developing, show the exact reason Supabase gave (status code and detail).
                if (HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
                    message += $" [{ex.Message}]";
                ModelState.AddModelError(nameof(ProjectForm.ImageFiles), message);
                HttpContext.RequestServices.GetRequiredService<ILogger<ProjectsController>>()
                    .LogError(ex, "Supabase Storage upload failed for {FileName}.", file.FileName);
                break;
            }
        }
        return savedUrls;
    }

    // Deletes only objects belonging to the configured Supabase bucket.
    private async Task RemoveStoredImagesAsync(IEnumerable<string> urls)
    {
        foreach (var url in urls)
        {
            try
            {
                await _storage.DeleteAsync(url, HttpContext.RequestAborted);
            }
            catch (HttpRequestException ex)
            {
                HttpContext.RequestServices.GetRequiredService<ILogger<ProjectsController>>()
                    .LogWarning(ex, "Could not remove Supabase Storage object {ImageUrl}.", url);
            }
        }
    }

    // Fills the course dropdown of the form from the database.
    private async Task FillCoursesAsync()
    {
        var courses = await _courses.GetAllAsync();
        ViewBag.Courses = courses
            .Select(c => new SelectListItem($"{c.Code} – {c.Title}", c.CourseId.ToString()))
            .ToList();
    }

    // Copies the form into a Project, for the repository.
    private static Project ToProject(ProjectForm form) => new()
    {
        ProjectId = form.ProjectId,
        CourseId = form.CourseId!.Value,
        Title = form.Title,
        Summary = form.Summary,
        Tools = form.Tools,
        CompletedOn = form.CompletedOn,
        VideoUrl = form.VideoUrl
    };

    // Checks the image box line by line with Regex.IsMatch. Returns the clean list of URLs.
    private List<string> CheckImageLines(ProjectForm form)
    {
        var lines = ImageUrlRules.SplitLines(form.ImageUrlsText);
        foreach (var problem in ImageUrlRules.Check(lines))
        {
            ModelState.AddModelError(nameof(ProjectForm.ImageUrlsText), problem);
        }
        return lines;
    }

    // GET /Editor/Projects
    public async Task<IActionResult> Index()
    {
        return View(await _projects.GetAllAsync());
    }

    // GET /Editor/Projects/Create?courseId=3
    public async Task<IActionResult> Create(long? courseId)
    {
        await FillCoursesAsync();
        return View(new ProjectForm { CourseId = courseId });
    }

    // POST /Editor/Projects/Create : the project and its images, in ONE transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectForm form)
    {
        var imageUrls = CheckImageLines(form);
        if (form.ImageFiles != null && form.ImageFiles.Sum(x => x.Length) > 25L * 1024 * 1024)
            ModelState.AddModelError(nameof(ProjectForm.ImageFiles), "The combined upload must be 25 MB or smaller.");
        if (!ModelState.IsValid)
        {
            await FillCoursesAsync();
            return View(form);
        }

        var uploadedUrls = await SaveUploadedImagesAsync(form);
        if (!ModelState.IsValid)
        {
            await RemoveStoredImagesAsync(uploadedUrls);
            await FillCoursesAsync();
            return View(form);
        }
        imageUrls.AddRange(uploadedUrls);

        try
        {
            await _projects.AddWithImagesAsync(ToProject(form), imageUrls);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            await RemoveStoredImagesAsync(uploadedUrls);
            DbErrors.Add(ModelState, ex);
            await FillCoursesAsync();
            return View(form);
        }
        catch
        {
            await RemoveStoredImagesAsync(uploadedUrls);
            throw;
        }

        TempData["Message"] = $"Project \"{form.Title}\" was added with {imageUrls.Count} image(s).";
        return RedirectToAction(nameof(Index));
    }

    // GET /Editor/Projects/Edit/5
    public async Task<IActionResult> Edit(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }

        var images = await _images.GetByProjectAsync(id);
        var form = new ProjectForm
        {
            ProjectId = project.ProjectId,
            CourseId = project.CourseId,
            Title = project.Title,
            Summary = project.Summary,
            Tools = project.Tools,
            CompletedOn = project.CompletedOn,
            VideoUrl = project.VideoUrl,
            ImageUrlsText = string.Join(Environment.NewLine, images.Select(i => i.ImageUrl))
        };

        await FillCoursesAsync();
        return View(form);
    }

    // POST /Editor/Projects/Edit/5 : the project and its new image list, in ONE transaction.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProjectForm form)
    {
        if (await _projects.GetByIdAsync(form.ProjectId) == null)
        {
            return NotFound();
        }

        var imageUrls = CheckImageLines(form);
        if (form.ImageFiles?.Sum(x => x.Length) > 25 * 1024 * 1024)
            ModelState.AddModelError(nameof(ProjectForm.ImageFiles), "The combined upload must be 25 MB or smaller.");
        if (!ModelState.IsValid)
        {
            await FillCoursesAsync();
            return View(form);
        }

        var previousImages = await _images.GetByProjectAsync(form.ProjectId);
        var uploadedUrls = await SaveUploadedImagesAsync(form);
        if (!ModelState.IsValid)
        {
            await RemoveStoredImagesAsync(uploadedUrls);
            await FillCoursesAsync();
            return View(form);
        }
        imageUrls.AddRange(uploadedUrls);

        try
        {
            await _projects.UpdateWithImagesAsync(ToProject(form), imageUrls);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            await RemoveStoredImagesAsync(uploadedUrls);
            DbErrors.Add(ModelState, ex);
            await FillCoursesAsync();
            return View(form);
        }
        catch
        {
            await RemoveStoredImagesAsync(uploadedUrls);
            throw;
        }

        var retainedUrls = new HashSet<string>(imageUrls, StringComparer.Ordinal);
        await RemoveStoredImagesAsync(previousImages.Select(x => x.ImageUrl).Where(url => !retainedUrls.Contains(url)));
        TempData["Message"] = $"Project \"{form.Title}\" was saved.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Editor/Projects/Delete/5 : ask first.
    public async Task<IActionResult> Delete(long id)
    {
        var project = await _projects.GetByIdAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        return View(project);
    }

    // POST /Editor/Projects/Delete/5 : the delete was confirmed. Its images go with it (ON DELETE CASCADE).
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        var images = await _images.GetByProjectAsync(id);
        await _projects.DeleteAsync(id);
        await RemoveStoredImagesAsync(images.Select(x => x.ImageUrl));
        TempData["Message"] = "The project and its stored images were deleted.";
        return RedirectToAction(nameof(Index));
    }
}