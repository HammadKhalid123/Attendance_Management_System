using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;
using System.Threading.Tasks;
using AttendanceManagementSystem.Models;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly AppDbContext _context;

        public StudentController(AppDbContext context)
        {
            _context = context;
        }

        // Optional alias: /Student/Dashboard -> /Student/Index
        public IActionResult Dashboard()
        {
            return RedirectToAction(nameof(Index));
        }

        // ============================
        // STUDENT DASHBOARD
        // ============================
        public async Task<IActionResult> Index()
{
    var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim == null)
        return RedirectToAction("Login", "Account");

    int userId = int.Parse(userIdClaim);

    var student = await _context.Users
        .Include(u => u.Role)
        .FirstOrDefaultAsync(u => u.UserId == userId);

    if (student == null)
        return RedirectToAction("Login", "Account");

    // Enrolled Courses using StudentCourse -> Course -> Section -> Batch
    var enrolledCourses = await _context.StudentCourses
        .Where(sc => sc.StudentId == userId)
        .Include(sc => sc.Course)
        .Include(sc => sc.Section)
            .ThenInclude(s => s.Batch)
        .Select(sc => new
        {
            CourseId = sc.CourseId,
            Course = sc.Course,
            Section = sc.Section,
            StudentSectionId = _context.StudentSections
                                .Where(ss => ss.StudentId == userId && ss.SectionId == sc.SectionId)
                                .Select(ss => ss.StudentSectionId)
                                .FirstOrDefault()
        })
        .ToListAsync();

    // Attendance statistics
    var studentSectionIds = enrolledCourses.Select(ec => ec.StudentSectionId).ToList();

    var totalClasses = await _context.Attendances
        .Where(a => studentSectionIds.Contains(a.StudentSectionId))
        .CountAsync();

    var presentCount = await _context.Attendances
        .Where(a => studentSectionIds.Contains(a.StudentSectionId) && a.Status == "Present")
        .CountAsync();

    var absentCount = await _context.Attendances
        .Where(a => studentSectionIds.Contains(a.StudentSectionId) && a.Status == "Absent")
        .CountAsync();

    var leaveCount = await _context.Attendances
        .Where(a => studentSectionIds.Contains(a.StudentSectionId) && a.Status == "Leave")
        .CountAsync();

    ViewBag.UserName = $"{student.FirstName} {student.LastName}";
    ViewBag.EnrolledCourses = enrolledCourses;
    ViewBag.TotalClasses = totalClasses;
    ViewBag.PresentCount = presentCount;
    ViewBag.AbsentCount = absentCount;
    ViewBag.LeaveCount = leaveCount;
    ViewBag.AttendancePercentage = totalClasses > 0
        ? (int)(((presentCount + leaveCount) * 100.0) / totalClasses)
        : 0;

    return View();
}

        // ============================
        // VIEW ATTENDANCE HISTORY
        // ============================
        public async Task<IActionResult> AttendanceHistory()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null)
                return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdClaim);

            var attendanceRecords = await _context.Attendances
                .Include(a => a.StudentSection)
                    .ThenInclude(ss => ss.Section)
                .Include(a => a.LectureSession)
                    .ThenInclude(ls => ls.Course)
                .Include(a => a.LectureSession)
                    .ThenInclude(ls => ls.Teacher)
                .Where(a => a.StudentSection.StudentId == userId)
                .OrderByDescending(a => a.LectureSession.LectureDate)
                .Select(a => new
                {
                    a.AttendanceId,
                    Date = a.LectureSession.LectureDate,
                    Course = a.LectureSession.Course,
                    Section = a.StudentSection.Section,
                    a.Status,
                    Remarks = a.LectureSession.LectureStatus,
                    StartTime = a.LectureSession.ScheduledStart,
                    EndTime = a.LectureSession.ScheduledEnd,
                    TeacherName = a.LectureSession.Teacher != null ? (a.LectureSession.Teacher.FirstName + " " + a.LectureSession.Teacher.LastName) : ""
                })
                .ToListAsync();

            var student = await _context.Users.FindAsync(userId);
            ViewBag.UserName = $"{student?.FirstName} {student?.LastName}";
            ViewBag.AttendanceRecords = attendanceRecords;

            return View();
        }

        // ============================
        // VIEW MY COURSES
        // ============================
        public async Task<IActionResult> MyCourses()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null)
                return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdClaim);

            var enrolledCourses = await _context.StudentCourses
                .Where(sc => sc.StudentId == userId)
                .Include(sc => sc.Course)
                .Include(sc => sc.Section)
                    .ThenInclude(s => s.Batch)
                .Select(sc => new
                {
                    CourseId = sc.CourseId,
                    Course = sc.Course,
                    Section = sc.Section,
                    StudentSectionId = _context.StudentSections
                                        .Where(ss => ss.StudentId == userId && ss.SectionId == sc.SectionId)
                                        .Select(ss => ss.StudentSectionId)
                                        .FirstOrDefault()
                })
                .ToListAsync();

            // For each course, calculate attendance percentage
            var coursesWithAttendance = new List<dynamic>();
            foreach (var ec in enrolledCourses)
            {
                var attendances = await _context.Attendances
                    .Where(a => a.StudentSectionId == ec.StudentSectionId)
                    .ToListAsync();

                var total = attendances.Count;
                var present = attendances.Count(a => a.Status == "Present");
                var leave = attendances.Count(a => a.Status == "Leave");
                var percentage = total > 0 ? (int)((present + leave) * 100.0 / total) : 0;

                coursesWithAttendance.Add(new
                {
                    ec.CourseId,
                    ec.Course,
                    ec.Section,
                    AttendancePercentage = percentage
                });
            }

            ViewBag.CoursesWithAttendance = coursesWithAttendance;
            return View();
        }

        // ============================
        // VIEW COURSE DETAILS
        // ============================
        public async Task<IActionResult> CourseDetails(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null)
                return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdClaim);

            // Get StudentCourse with navigation properties loaded
            var studentCourse = await _context.StudentCourses
                .Include(sc => sc.Course)
                .Include(sc => sc.Section)
                    .ThenInclude(s => s.Batch)
                .Where(sc => sc.StudentId == userId && sc.CourseId == id)
                .FirstOrDefaultAsync();

            if (studentCourse == null)
                return NotFound();

            // Get StudentSection for attendance lookup
            var studentSection = await _context.StudentSections
                .Where(ss => ss.StudentId == userId && ss.SectionId == studentCourse.SectionId)
                .FirstOrDefaultAsync();

            if (studentSection == null)
                return NotFound();

            // Get the teacher for this course and section
            var teacher = await _context.TeacherCourses
                .Where(tc => tc.CourseId == id && tc.SectionId == studentCourse.SectionId)
                .Include(tc => tc.Teacher)
                .Select(tc => tc.Teacher)
                .FirstOrDefaultAsync();

            ViewBag.Teacher = teacher;

            // Get attendance records
            var attendanceRecords = await _context.Attendances
                .Include(a => a.LectureSession)
                .Where(a => a.StudentSectionId == studentSection.StudentSectionId)
                .OrderByDescending(a => a.LectureSession.LectureDate)
                .Select(a => new
                {
                    Date = a.LectureSession.LectureDate,
                    a.Status,
                    Remarks = a.LectureSession.LectureStatus
                })
                .ToListAsync();

            ViewBag.StudentCourse = new
            {
                Course = studentCourse.Course,
                Section = studentCourse.Section
            };

            ViewBag.AttendanceRecords = attendanceRecords;

            return View();
        }

        // ============================
        // STUDENT PROFILE - GET
        // ============================
        public async Task<IActionResult> Profile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null)
                return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdClaim);

            var student = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (student == null)
                return RedirectToAction("Login", "Account");

            return View(student);
        }

        // ============================
        // STUDENT PROFILE - POST
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(string firstName, string lastName, string email, string? phone)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null)
                return RedirectToAction("Login", "Account");

            int userId = int.Parse(userIdClaim);

            var student = await _context.Users.FindAsync(userId);
            if (student == null)
                return RedirectToAction("Login", "Account");

            // Validate
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
            {
                TempData["ErrorMessage"] = "First Name, Last Name, and Email are required.";
                return View(student);
            }

            // Check if email is already used by another user
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email && u.UserId != userId);
            if (existingUser != null)
            {
                TempData["ErrorMessage"] = "This email is already in use by another account.";
                return View(student);
            }

            // Update user
            student.FirstName = firstName.Trim();
            student.LastName = lastName.Trim();
            student.Email = email.Trim();
            student.Phone = phone?.Trim();

            try
            {
                _context.Update(student);
                await _context.SaveChangesAsync();

                // Update session
                HttpContext.Session.SetString("UserName", $"{student.FirstName} {student.LastName}");

                TempData["SuccessMessage"] = "Profile updated successfully!";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while updating your profile.";
            }

            return View(student);
        }
    }
}
