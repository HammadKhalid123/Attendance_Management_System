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
    public class StudentSectionController : Controller
    {
        private readonly AppDbContext _context;

        public StudentSectionController(AppDbContext context)
        {
            _context = context;
        }

        // GET: StudentSection
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.StudentSections
                .Include(s => s.Section)
                    .ThenInclude(s => s.Batch)
                .Include(s => s.Student);
            return View(await appDbContext.ToListAsync());
        }

        // GET: StudentSection/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var studentSection = await _context.StudentSections
                .Include(s => s.Section)
                    .ThenInclude(s => s.Batch)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(m => m.StudentSectionId == id);
            if (studentSection == null)
            {
                return NotFound();
            }

            return View(studentSection);
        }

        // GET: StudentSection/Create
        public IActionResult Create()
        {
            // Clear any lingering TempData messages
            TempData.Remove("SuccessMessage");

            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new SelectListItem
                {
                    Value = s.SectionId.ToString(),
                    Text = s.SectionName + " (" + s.Batch.BatchName + ")"
                })
                .OrderBy(x => x.Text)
                .ToList();

            // Only show students who are NOT enrolled in any section
            var enrolledStudentIds = _context.StudentSections
                .Select(ss => ss.StudentId)
                .Distinct()
                .ToList();

            var students = _context.Users
                .AsNoTracking()
                .Where(u => u.RoleId == 3 && !enrolledStudentIds.Contains(u.UserId))
                .Select(u => new SelectListItem
                {
                    Value = u.UserId.ToString(),
                    Text = u.FirstName + " " + u.LastName
                })
                .OrderBy(x => x.Text)
                .ToList();

            var viewModel = new StudentSectionCreateViewModel
            {
                Sections = sections,
                Students = students
            };

            return View(viewModel);
        }

        // POST: StudentSection/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudentSectionCreateViewModel model)
        {
            if (model.SelectedStudentIds == null || !model.SelectedStudentIds.Any())
            {
                ModelState.AddModelError("SelectedStudentIds", "Please select at least one student.");
            }

            if (!ModelState.IsValid)
            {
                var sectionsList = _context.Sections
                    .AsNoTracking()
                    .Include(s => s.Batch)
                    .Select(s => new SelectListItem
                    {
                        Value = s.SectionId.ToString(),
                        Text = s.SectionName + " (" + s.Batch.BatchName + ")",
                        Selected = s.SectionId == model.SectionId
                    })
                    .OrderBy(x => x.Text)
                    .ToList();

                // Only show students who are NOT enrolled in any section
                var enrolledStudentIds = _context.StudentSections
                    .Select(ss => ss.StudentId)
                    .Distinct()
                    .ToList();

                var studentsList = _context.Users
                    .AsNoTracking()
                    .Where(u => u.RoleId == 3 && !enrolledStudentIds.Contains(u.UserId))
                    .Select(u => new SelectListItem
                    {
                        Value = u.UserId.ToString(),
                        Text = u.FirstName + " " + u.LastName,
                        Selected = model.SelectedStudentIds != null && model.SelectedStudentIds.Contains(u.UserId)
                    })
                    .OrderBy(x => x.Text)
                    .ToList();

                model.Sections = sectionsList;
                model.Students = studentsList;

                return View(model);
            }

            foreach (var studentId in model.SelectedStudentIds.Distinct())
            {
                var exists = await _context.StudentSections
                    .AnyAsync(ss => ss.StudentId == studentId && ss.SectionId == model.SectionId);

                if (!exists)
                {
                    _context.StudentSections.Add(new StudentSection
                    {
                        StudentId = studentId,
                        SectionId = model.SectionId,
                        EnrolledAt = DateTime.UtcNow
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Student-Section assignments created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // GET: StudentSection/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var studentSection = await _context.StudentSections
                .Include(ss => ss.Section)
                .FirstOrDefaultAsync(ss => ss.StudentSectionId == id);

            if (studentSection == null)
            {
                return NotFound();
            }

            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var batches = _context.Batches
                .AsNoTracking()
                .OrderBy(b => b.BatchName)
                .ToList();

            var students = _context.Users
                .AsNoTracking()
                .Where(u => u.RoleId == 3)
                .Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName })
                .OrderBy(x => x.FullName)
                .ToList();

            ViewData["BatchId"] = new SelectList(batches, "BatchId", "BatchName", studentSection.Section?.BatchId);
            ViewData["SectionId"] = new SelectList(sections, "SectionId", "DisplayName", studentSection.SectionId);
            ViewData["StudentId"] = new SelectList(students, "UserId", "FullName", studentSection.StudentId);
            return View(studentSection);
        }

        // POST: StudentSection/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("StudentSectionId,StudentId,SectionId,EnrolledAt")] StudentSection studentSection)
        {
            if (id != studentSection.StudentSectionId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(studentSection);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Student-Section assignment updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StudentSectionExists(studentSection.StudentSectionId))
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
            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var students = _context.Users
                .AsNoTracking()
                .Where(u => u.RoleId == 3)
                .Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName })
                .OrderBy(x => x.FullName)
                .ToList();

            ViewData["SectionId"] = new SelectList(sections, "SectionId", "DisplayName", studentSection.SectionId);
            ViewData["StudentId"] = new SelectList(students, "UserId", "FullName", studentSection.StudentId);
            return View(studentSection);
        }

        // GET: StudentSection/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var studentSection = await _context.StudentSections
                .Include(s => s.Section)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(m => m.StudentSectionId == id);
            if (studentSection == null)
            {
                return NotFound();
            }

            return View(studentSection);
        }

        // POST: StudentSection/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var studentSection = await _context.StudentSections.FindAsync(id);
            if (studentSection != null)
            {
                _context.StudentSections.Remove(studentSection);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Student-Section assignment deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Student-Section assignment not found.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool StudentSectionExists(int id)
        {
            return _context.StudentSections.Any(e => e.StudentSectionId == id);
        }
    }
}
