using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AttendanceManagementSystem.Models;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TimetableController : Controller
    {
        private readonly AppDbContext _context;

        public TimetableController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Timetable
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.TimeTables.Include(t => t.Course).Include(t => t.Section).Include(t => t.Teacher);
            return View(await appDbContext.ToListAsync());
        }

        // GET: Timetable/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var timeTable = await _context.TimeTables
                .Include(t => t.Course)
                .Include(t => t.Section)
                .Include(t => t.Teacher)
                .FirstOrDefaultAsync(m => m.TimeTableId == id);
            if (timeTable == null)
            {
                return NotFound();
            }

            return View(timeTable);
        }

        // GET: Timetable/Create
        public IActionResult Create()
        {
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "CourseName");
            ViewData["SectionId"] = new SelectList(
                _context.Sections.Include(s => s.Batch).Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" }),
                "SectionId", "DisplayName");
            ViewData["TeacherId"] = new SelectList(
                _context.Users.Where(u => u.RoleId == 2).Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName }),
                "UserId", "FullName");
            return View();
        }

        // POST: Timetable/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TimeTableId,CourseId,SectionId,TeacherId,DayOfWeek,StartTime,EndTime,Room")] TimeTable timeTable)
        {
            // Remove navigation properties from validation as they are not part of the form submission
            ModelState.Remove("Course");
            ModelState.Remove("Section");
            ModelState.Remove("Teacher");
            ModelState.Remove("LectureSessions");

            if (ModelState.IsValid)
            {
                timeTable.CreatedAt = DateTime.Now;
                _context.Add(timeTable);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            
            // If we got here, something failed. Let's inspect errors.
            var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            foreach (var error in errors)
            {
                System.Diagnostics.Debug.WriteLine($"Validation Error: {error}");
            }

            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "CourseName", timeTable.CourseId);
            ViewData["SectionId"] = new SelectList(
                _context.Sections.Include(s => s.Batch).Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" }),
                "SectionId", "DisplayName", timeTable.SectionId);
            ViewData["TeacherId"] = new SelectList(
                _context.Users.Where(u => u.RoleId == 2).Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName }),
                "UserId", "FullName", timeTable.TeacherId);
            return View(timeTable);
        }

        // GET: Timetable/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var timeTable = await _context.TimeTables.FindAsync(id);
            if (timeTable == null)
            {
                return NotFound();
            }
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "CourseName", timeTable.CourseId);
            ViewData["SectionId"] = new SelectList(
                _context.Sections.Include(s => s.Batch).Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" }),
                "SectionId", "DisplayName", timeTable.SectionId);
            ViewData["TeacherId"] = new SelectList(
                _context.Users.Where(u => u.RoleId == 2).Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName }),
                "UserId", "FullName", timeTable.TeacherId);
            return View(timeTable);
        }

        // POST: Timetable/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("TimeTableId,CourseId,SectionId,TeacherId,DayOfWeek,StartTime,EndTime,Room,CreatedAt")] TimeTable timeTable)
        {
            if (id != timeTable.TimeTableId)
            {
                return NotFound();
            }

            // Remove navigation properties from validation
            ModelState.Remove("Course");
            ModelState.Remove("Section");
            ModelState.Remove("Teacher");
            ModelState.Remove("LectureSessions");

            if (ModelState.IsValid)
            {
                try
                {
                    // Ensure CreatedAt is preserved if not provided (though it should be via hidden field)
                    if (timeTable.CreatedAt == DateTime.MinValue)
                    {
                        var existing = await _context.TimeTables.AsNoTracking().FirstOrDefaultAsync(t => t.TimeTableId == id);
                        if (existing != null)
                        {
                            timeTable.CreatedAt = existing.CreatedAt;
                        }
                        else
                        {
                            timeTable.CreatedAt = DateTime.UtcNow; // Fallback
                        }
                    }

                    _context.Update(timeTable);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TimeTableExists(timeTable.TimeTableId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "CourseName", timeTable.CourseId);
            ViewData["SectionId"] = new SelectList(
                _context.Sections.Include(s => s.Batch).Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" }),
                "SectionId", "DisplayName", timeTable.SectionId);
            ViewData["TeacherId"] = new SelectList(
                _context.Users.Where(u => u.RoleId == 2).Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName }),
                "UserId", "FullName", timeTable.TeacherId);
            return View(timeTable);
        }

        // GET: Timetable/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var timeTable = await _context.TimeTables
                .Include(t => t.Course)
                .Include(t => t.Section)
                .Include(t => t.Teacher)
                .FirstOrDefaultAsync(m => m.TimeTableId == id);
            if (timeTable == null)
            {
                return NotFound();
            }

            return View(timeTable);
        }

        // POST: Timetable/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var timeTable = await _context.TimeTables.FindAsync(id);
                if (timeTable != null)
                {
                    _context.TimeTables.Remove(timeTable);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Timetable deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                // Check if it's a foreign key constraint error
                if (ex.InnerException?.Message.Contains("REFERENCE constraint") == true || 
                    ex.InnerException?.Message.Contains("FK_") == true)
                {
                    TempData["ErrorMessage"] = "Cannot delete this timetable because it has associated lecture sessions. Please delete the lecture sessions first.";
                }
                else
                {
                    TempData["ErrorMessage"] = "An error occurred while deleting the timetable. Please try again.";
                }
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        private bool TimeTableExists(int id)
        {
            return _context.TimeTables.Any(e => e.TimeTableId == id);
        }
    }
}
