using System;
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
    public class StudentCourseController : Controller
    {
        private readonly AppDbContext _context;

        public StudentCourseController(AppDbContext context)
        {
            _context = context;
        }

        // ===================== INDEX =====================
        public async Task<IActionResult> Index()
        {
            if (!IsDashboardRequest())
            {
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Index", "StudentCourse") });
            }

            var data = _context.StudentCourses
                .Include(s => s.Student)
                .Include(s => s.Course)
                .Include(s => s.Section);

            return View(await data.ToListAsync());
        }

        // ===================== DETAILS =====================
        public async Task<IActionResult> Details(int? id)
        {
            if (!IsDashboardRequest())
            {
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Details", "StudentCourse", new { id }) });
            }

            if (id == null) return NotFound();

            var studentCourse = await _context.StudentCourses
                .Include(s => s.Student)
                .Include(s => s.Course)
                .Include(s => s.Section)
                    .ThenInclude(sec => sec.Batch)
                .FirstOrDefaultAsync(s => s.StudentCourseId == id);

            if (studentCourse == null) return NotFound();

            var teacherCourse = await _context.TeacherCourses
                .Include(tc => tc.Teacher)
                .FirstOrDefaultAsync(tc =>
                    tc.CourseId == studentCourse.CourseId &&
                    tc.SectionId == studentCourse.SectionId);

            ViewBag.TeacherName = teacherCourse != null
                ? teacherCourse.Teacher.FirstName + " " + teacherCourse.Teacher.LastName
                : "N/A";

            return View(studentCourse);
        }

        // ===================== AJAX: SECTIONS =====================
        [HttpGet]
        public IActionResult GetSectionsByBatch(int batchId)
        {
            var sections = _context.Sections
                .Where(s => s.BatchId == batchId)
                .Select(s => new
                {
                    sectionId = s.SectionId,
                    sectionName = s.SectionName
                })
                .ToList();

            return Json(sections);
        }

        // ===================== AJAX: STUDENTS =====================
        [HttpGet]
        public IActionResult GetStudentsBySection(int sectionId)
        {
            var students = _context.StudentSections
                .Where(ss => ss.SectionId == sectionId)
                .Include(ss => ss.Student)
                .Select(ss => new
                {
                    userId = ss.Student.UserId,
                    fullName = ss.Student.FirstName + " " + ss.Student.LastName
                })
                .ToList();

            return Json(students);
        }

        // ===================== AJAX: COURSES BY SECTION =====================
        [HttpGet]
        public IActionResult GetCoursesBySection(int sectionId)
        {
            var courses = _context.TeacherCourses
                .Where(tc => tc.SectionId == sectionId)
                .Include(tc => tc.Course)
                .Select(tc => new
                {
                    courseId = tc.Course.CourseId,
                    courseName = tc.Course.CourseName
                })
                .Distinct()
                .ToList();

            return Json(courses);
        }

        // ===================== CREATE (GET) =====================
        public IActionResult Create()
        {
            if (!IsDashboardRequest())
            {
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Create", "StudentCourse") });
            }

            ViewBag.BatchId = new SelectList(_context.Batches, "BatchId", "BatchName");
            ViewBag.CourseId = new SelectList(_context.Courses, "CourseId", "CourseName");
            

            return View();
        }

        // ===================== CREATE (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudentCourse studentCourse)
        {
            ModelState.Remove("Batch");
            ModelState.Remove("Student");
            ModelState.Remove("Course");
            ModelState.Remove("Section");

            if (!ModelState.IsValid)
            {
                if (IsDashboardRequest())
                {
                    ViewBag.BatchId = new SelectList(_context.Batches, "BatchId", "BatchName");
                    ViewBag.CourseId = new SelectList(_context.Courses, "CourseId", "CourseName");
                    return View(studentCourse);
                }
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Create", "StudentCourse") });
            }

            studentCourse.EnrolledAt = DateTime.Now;
            _context.StudentCourses.Add(studentCourse);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Student Course Assigned Successfully";
            
            if (IsDashboardRequest())
            {
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Index", "StudentCourse") });
        }

        // ===================== EDIT (GET) =====================
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsDashboardRequest())
            {
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Edit", "StudentCourse", new { id }) });
            }

            if (id == null) return NotFound();

            var studentCourse = await _context.StudentCourses
                .Include(s => s.Section)
                .ThenInclude(sec => sec.Batch)
                .FirstOrDefaultAsync(s => s.StudentCourseId == id);

            if (studentCourse == null) return NotFound();

            studentCourse.BatchId = studentCourse.Section.BatchId;

            ViewBag.BatchId = new SelectList(_context.Batches, "BatchId", "BatchName", studentCourse.BatchId);
            ViewBag.CourseId = new SelectList(_context.Courses, "CourseId", "CourseName", studentCourse.CourseId);

            return View(studentCourse);
        }

        // ===================== EDIT (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, StudentCourse studentCourse)
        {
            if (id != studentCourse.StudentCourseId) return NotFound();

            ModelState.Remove("Batch");
            ModelState.Remove("Student");
            ModelState.Remove("Course");
            ModelState.Remove("Section");

            if (!ModelState.IsValid)
            {
                if (IsDashboardRequest())
                {
                    ViewBag.BatchId = new SelectList(_context.Batches, "BatchId", "BatchName");
                    ViewBag.CourseId = new SelectList(_context.Courses, "CourseId", "CourseName");
                    return View(studentCourse);
                }
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Edit", "StudentCourse", new { id }) });
            }

            _context.Update(studentCourse);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Student Course Updated Successfully";
            
            if (IsDashboardRequest())
            {
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Index", "StudentCourse") });
        }

        // ===================== DELETE =====================
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsDashboardRequest())
            {
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Delete", "StudentCourse", new { id }) });
            }

            if (id == null) return NotFound();

            var studentCourse = await _context.StudentCourses
                .Include(s => s.Student)
                .Include(s => s.Course)
                .FirstOrDefaultAsync(s => s.StudentCourseId == id);

            if (studentCourse == null) return NotFound();

            return View(studentCourse);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var studentCourse = await _context.StudentCourses.FindAsync(id);
            if (studentCourse != null)
            {
                _context.StudentCourses.Remove(studentCourse);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Student course assignment deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Student course assignment not found.";
            }

            if (IsDashboardRequest())
            {
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Index", "StudentCourse") });
        }

        private bool IsDashboardRequest()
        {
            return Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        }
    }
}
