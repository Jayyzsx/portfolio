using Microsoft.AspNetCore.Mvc;
using Npgsql;
using portfolio.Data;
using portfolio.Helpers;
using portfolio.Models;

namespace portfolio.Areas.Editor.Controllers;

// EDITOR side: add, edit and delete courses.
public class CoursesController : EditorController
{
    private readonly CourseRepository _courses;

    public CoursesController(CourseRepository courses)
    {
        _courses = courses;
    }

    // GET /Editor/Courses
    public async Task<IActionResult> Index()
    {
        return View(await _courses.GetAllAsync());
    }

    // GET /Editor/Courses/Create
    public IActionResult Create()
    {
        return View(new Course());
    }

    // POST /Editor/Courses/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Course course)
    {
        if (!ModelState.IsValid)
        {
            return View(course);
        }

        try
        {
            await _courses.AddAsync(course);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            DbErrors.Add(ModelState, ex);      // e.g. 23505: the code is already used
            return View(course);
        }

        TempData["Message"] = $"Course {course.Code} was added.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Editor/Courses/Edit/5
    public async Task<IActionResult> Edit(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST /Editor/Courses/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Course course)
    {
        if (!ModelState.IsValid)
        {
            return View(course);
        }

        try
        {
            await _courses.UpdateAsync(course);
        }
        catch (PostgresException ex) when (DbErrors.IsKnown(ex))
        {
            DbErrors.Add(ModelState, ex);
            return View(course);
        }

        TempData["Message"] = $"Course {course.Code} was saved.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Editor/Courses/Delete/5 : ask first.
    public async Task<IActionResult> Delete(long id)
    {
        var course = await _courses.GetByIdAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST /Editor/Courses/Delete/5 : the delete was confirmed.
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        try
        {
            await _courses.DeleteAsync(id);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            // 23503: the course still has projects, so the database refuses (ON DELETE RESTRICT).
            var course = await _courses.GetByIdAsync(id);
            if (course == null)
            {
                return NotFound();
            }
            ViewBag.Error = "This course still has projects, so the database will not delete it. Delete or move its projects first.";
            return View("Delete", course);
        }

        TempData["Message"] = "The course was deleted.";
        return RedirectToAction(nameof(Index));
    }
}
