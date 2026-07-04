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
    public class TeacherCourseController : Controller
    {
        private readonly AppDbContext _context;

        public TeacherCourseController(AppDbContext context)
        {
            _context = context;
        }

        // GET: TeacherCourse
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.TeacherCourses.Include(t => t.Course).Include(t => t.Section).ThenInclude(s => s.Batch).Include(t => t.Teacher);
            return View(await appDbContext.ToListAsync());
        }

        // GET: TeacherCourse/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var teacherCourse = await _context.TeacherCourses
                .Include(t => t.Course)
                 .Include(t => t.Section)
                    .ThenInclude(s => s.Batch)
                .Include(t => t.Teacher)
                .FirstOrDefaultAsync(m => m.TeacherCourseId == id);
            if (teacherCourse == null)
            {
                return NotFound();
            }

            return View(teacherCourse);
        }

        // API: Get sections by batch
        [HttpGet]
        public IActionResult GetSectionsByBatch(int batchId)
        {
            var sections = _context.Sections
                .Where(s => s.BatchId == batchId)
                .Select(s => new { sectionId = s.SectionId, sectionName = s.SectionName })
                .ToList();
            return Json(sections);
        }

        // GET: TeacherCourse/Create
        public IActionResult Create()
        {
            var viewModel = new TeacherCourseViewModel
            {
                Teachers = _context.Users.Where(u => u.Role.RoleName == "Teacher").ToList(),
                Courses = _context.Courses.ToList(),
                Batches = _context.Batches.ToList()
            };
            return View(viewModel);
        }

        // POST: TeacherCourse/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TeacherCourseViewModel model)
        {
            if (model.SectionIds == null || !model.SectionIds.Any())
            {
                ModelState.AddModelError("SectionIds", "Please select at least one section.");
            }

            if (ModelState.IsValid)
            {
                foreach (var sectionId in model.SectionIds)
                {
                    var teacherCourse = new TeacherCourse
                    {
                        TeacherId = model.TeacherId,
                        CourseId = model.CourseId,
                        SectionId = sectionId,
                        AssignedAt = DateTime.UtcNow
                    };
                    _context.Add(teacherCourse);
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Teacher course assignment created successfully.";
                return RedirectToAction(nameof(Index));
            }

            model.Teachers = _context.Users.Where(u => u.Role.RoleName == "Teacher").ToList();
            model.Courses = _context.Courses.ToList();
            model.Batches = _context.Batches.ToList();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetSectionsForBatch(int batchId, int? teacherId, int? courseId)
        {
            var sections = await _context.Sections
                                        .Where(s => s.BatchId == batchId)
                                        .ToListAsync();

            var assignedSectionIds = new List<int>();
            if (teacherId.HasValue && courseId.HasValue)
            {
                assignedSectionIds = await _context.TeacherCourses
                                                   .Where(tc => tc.TeacherId == teacherId.Value && 
                                                                tc.CourseId == courseId.Value &&
                                                                tc.Section.BatchId == batchId)
                                                   .Select(tc => tc.SectionId)
                                                   .ToListAsync();
            }

            var sectionViewModels = sections.Select(s => new SectionViewModel
            {
                SectionId = s.SectionId,
                SectionName = s.SectionName,
                IsSelected = assignedSectionIds.Contains(s.SectionId)
            }).ToList();

            return PartialView("_SectionsCheckboxes", sectionViewModels);
        }


        // GET: TeacherCourse/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var teacherCourse = await _context.TeacherCourses.Include(tc => tc.Section).FirstOrDefaultAsync(tc => tc.TeacherCourseId == id);
            if (teacherCourse == null)
            {
                return NotFound();
            }

            var assignedSections = await _context.TeacherCourses
                .Where(tc => tc.TeacherId == teacherCourse.TeacherId && tc.CourseId == teacherCourse.CourseId)
                .Select(tc => tc.SectionId)
                .ToListAsync();

            var viewModel = new TeacherCourseViewModel
            {
                TeacherId = teacherCourse.TeacherId,
                CourseId = teacherCourse.CourseId,
                BatchId = teacherCourse.Section.BatchId,
                SectionIds = assignedSections,
                Teachers = _context.Users.Where(u => u.Role.RoleName == "Teacher").ToList(),
                Courses = _context.Courses.ToList(),
                Batches = _context.Batches.ToList()
            };

            return View(viewModel);
        }

        // POST: TeacherCourse/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TeacherCourseViewModel model)
        {
            if (model.SectionIds == null || !model.SectionIds.Any())
            {
                ModelState.AddModelError("SectionIds", "Please select at least one section.");
            }

            if (ModelState.IsValid)
            {
                var existingAssignments = await _context.TeacherCourses
                    .Where(tc => tc.TeacherId == model.TeacherId && tc.CourseId == model.CourseId)
                    .ToListAsync();

                // Remove unselected sections
                var sectionsToRemove = existingAssignments.Where(ea => !model.SectionIds.Contains(ea.SectionId));
                _context.TeacherCourses.RemoveRange(sectionsToRemove);

                // Add newly selected sections
                var existingSectionIds = existingAssignments.Select(ea => ea.SectionId);
                var sectionsToAdd = model.SectionIds.Except(existingSectionIds);
                foreach (var sectionId in sectionsToAdd)
                {
                    var teacherCourse = new TeacherCourse
                    {
                        TeacherId = model.TeacherId,
                        CourseId = model.CourseId,
                        SectionId = sectionId,
                        AssignedAt = DateTime.UtcNow
                    };
                    _context.Add(teacherCourse);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Teacher course assignment updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            model.Teachers = _context.Users.Where(u => u.Role.RoleName == "Teacher").ToList();
            model.Courses = _context.Courses.ToList();
            model.Batches = _context.Batches.ToList();
            return View(model);
        }

        // GET: TeacherCourse/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var teacherCourse = await _context.TeacherCourses
                .Include(t => t.Course)
                .Include(t => t.Section)
                    .ThenInclude(s => s.Batch)
                .Include(t => t.Teacher)
                .FirstOrDefaultAsync(m => m.TeacherCourseId == id);
            if (teacherCourse == null)
            {
                return NotFound();
            }

            return View(teacherCourse);
        }

        // POST: TeacherCourse/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var teacherCourse = await _context.TeacherCourses.FindAsync(id);
            if (teacherCourse != null)
            {
                _context.TeacherCourses.Remove(teacherCourse);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Teacher course assignment deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Teacher course assignment not found.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool TeacherCourseExists(int id)
        {
            return _context.TeacherCourses.Any(e => e.TeacherCourseId == id);
        }
    }
}
