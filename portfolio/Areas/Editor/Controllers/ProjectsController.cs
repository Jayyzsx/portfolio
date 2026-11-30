using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;
using portfolio.Data;
using portfolio.Helpers;
using portfolio.Models;

namespace portfolio.Areas.Editor.Controllers;

// EDITOR side: add, edit and delete projects. A project and its image URLs are saved TOGETHER,
// in one transaction (ProjectRepository.AddWithImagesAsync and UpdateWithImagesAsync).
public class ProjectsController : EditorController
{
    private readonly ProjectRepository _projects;
    private readonly ProjectImageRepository _images;
    private readonly CourseRepository _courses;

    public ProjectsController(ProjectRepository projects, ProjectImageRepository images, CourseRepository courses)
    {
        _projects = projects;
        _images = images;
        _courses = courses;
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
        ProjectId   = form.ProjectId,
        CourseId    = form.CourseId!.Value,
        Title       = form.Title,
        Summary     = form.Summary,
        Tools       = form.Tools,
        CompletedOn = form.CompletedOn,
        VideoUrl    = form.VideoUrl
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
        if (!ModelState.IsValid)
        {
            await FillCoursesAsync();
            return View(form);
        }

        try
        {
            await _projects.AddWithImagesAsync(ToProject(form), imageUrls);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            // The transaction was rolled back inside the repository: NOTHING was saved.
            DbErrors.Add(ModelState, ex);
            await FillCoursesAsync();
            return View(form);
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
            ProjectId     = project.ProjectId,
            CourseId      = project.CourseId,
            Title         = project.Title,
            Summary       = project.Summary,
            Tools         = project.Tools,
            CompletedOn   = project.CompletedOn,
            VideoUrl      = project.VideoUrl,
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
        if (!ModelState.IsValid)
        {
            await FillCoursesAsync();
            return View(form);
        }

        try
        {
            await _projects.UpdateWithImagesAsync(ToProject(form), imageUrls);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            // Rolled back: the project and its OLD images are exactly as they were.
            DbErrors.Add(ModelState, ex);
            await FillCoursesAsync();
            return View(form);
        }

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
        await _projects.DeleteAsync(id);
        TempData["Message"] = "The project and its images were deleted.";
        return RedirectToAction(nameof(Index));
    }
}
