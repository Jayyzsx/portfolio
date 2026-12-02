using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Helpers;
using portfolio.Models;
using portfolio.Services;

namespace portfolio.Areas.Editor.Controllers;

// EDITOR side: add, edit and delete ONE image of a project at a time.
// (The whole list can also be replaced from the project form, inside a transaction.)
public class ImagesController : EditorController
{
    private readonly ProjectRepository _projects;
    private readonly ProjectImageRepository _images;
    private readonly SupabaseStorageService _storage;

    public ImagesController(ProjectRepository projects, ProjectImageRepository images, SupabaseStorageService storage)
    {
        _projects = projects;
        _images = images;
        _storage = storage;
    }

    // GET /Editor/Images?projectId=5 : the images of one project.
    public async Task<IActionResult> Index(long projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
        {
            return NotFound();
        }

        var details = new ProjectDetails
        {
            Project = project,
            Images = await _images.GetByProjectAsync(projectId)
        };
        return View(details);
    }

    // GET /Editor/Images/Create?projectId=5
    public async Task<IActionResult> Create(long projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);
        if (project == null)
        {
            return NotFound();
        }

        ViewBag.ProjectTitle = project.Title;
        var existing = await _images.GetByProjectAsync(projectId);
        return View(new ProjectImage { ProjectId = projectId, SortOrder = (short)existing.Count });
    }

    // POST /Editor/Images/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectImage image)
    {
        var project = await _projects.GetByIdAsync(image.ProjectId);
        if (project == null)
        {
            return NotFound();
        }
        ViewBag.ProjectTitle = project.Title;

        if (!ModelState.IsValid)
        {
            return View(image);
        }

        try
        {
            await _images.AddAsync(image);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            DbErrors.Add(ModelState, ex, nameof(ProjectImage.ImageUrl));   // 23505: this project already has that URL
            return View(image);
        }

        TempData["Message"] = "The image was added.";
        return RedirectToAction(nameof(Index), new { projectId = image.ProjectId });
    }

    // GET /Editor/Images/Edit/7
    public async Task<IActionResult> Edit(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }

        var project = await _projects.GetByIdAsync(image.ProjectId);
        ViewBag.ProjectTitle = project?.Title ?? "";
        return View(image);
    }

    // POST /Editor/Images/Edit/7
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProjectImage image)
    {
        var project = await _projects.GetByIdAsync(image.ProjectId);
        if (project == null)
        {
            return NotFound();
        }
        ViewBag.ProjectTitle = project.Title;

        if (!ModelState.IsValid)
        {
            return View(image);
        }

        try
        {
            await _images.UpdateAsync(image);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            DbErrors.Add(ModelState, ex, nameof(ProjectImage.ImageUrl));
            return View(image);
        }

        TempData["Message"] = "The image was saved.";
        return RedirectToAction(nameof(Index), new { projectId = image.ProjectId });
    }

    // GET /Editor/Images/Delete/7 : ask first.
    public async Task<IActionResult> Delete(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }
        return View(image);
    }

    // POST /Editor/Images/Delete/7
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        var image = await _images.GetByIdAsync(id);
        if (image == null)
        {
            return NotFound();
        }

        // Remove the object first so a Storage failure does not orphan the database row.
        await _storage.DeleteAsync(image.ImageUrl, HttpContext.RequestAborted);
        await _images.DeleteAsync(id);
        TempData["Message"] = "The image and its stored file were deleted.";
        return RedirectToAction(nameof(Index), new { projectId = image.ProjectId });
    }
}
