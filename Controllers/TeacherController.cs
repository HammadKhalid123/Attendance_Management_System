using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using AttendanceManagementSystem.Models;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Teacher")]
    public class TeacherController : Controller
    {
        private readonly AppDbContext _context;

        public TeacherController(AppDbContext context)
        {
            _context = context;
        }

        // Optional alias: /Teacher/Dashboard -> /Teacher/Index
        public IActionResult Dashboard()
        {
            return RedirectToAction(nameof(Index));
        }

        // Dashboard: list teacher's lectures
        public async Task<IActionResult> Index()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var today = DateOnly.FromDateTime(DateTime.Now);

            var lectures = await _context.LectureSessions
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Where(ls => ls.TeacherId == userId && ls.LectureDate == today)
                .OrderBy(ls => ls.ScheduledStart)
                .ToListAsync();

            var lectureIds = lectures.Select(l => l.LectureSessionId).ToList();
            var lecturesWithAttendance = await _context.Attendances
                .Where(a => lectureIds.Contains(a.LectureSessionId))
                .Select(a => a.LectureSessionId)
                .Distinct()
                .ToListAsync();
            var attendanceSet = new HashSet<int>(lecturesWithAttendance);

            var now = DateTime.Now;
            var model = lectures.Select(l => new LectureViewModel
            {
                LectureSessionId = l.LectureSessionId,
                CourseName = l.Course?.CourseName ?? "-",
                CourseCode = l.Course?.CourseCode ?? "-",
                SectionName = l.Section?.SectionName ?? "-",
                ScheduledStart = l.ScheduledStart,
                IsOpen = l.LectureStatus == "Ongoing" || (now >= l.ScheduledStart.AddMinutes(1) && !l.IsLocked),
                HasAttendance = attendanceSet.Contains(l.LectureSessionId),
                Status = l.LectureStatus,
                IsLockedByTime = now > l.ScheduledStart.AddMinutes(10)
            }).ToList();

            // Get total scheduled classes from timetable for this teacher
            var totalScheduledClasses = await _context.TimeTables
                .Where(tt => tt.TeacherId == userId)
                .CountAsync();
            ViewBag.TotalScheduledClasses = totalScheduledClasses;

            return View(model);
        }

        // GET: Take / view attendance for a lecture
        public async Task<IActionResult> LectureAttendance(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var lecture = await _context.LectureSessions
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .FirstOrDefaultAsync(ls => ls.LectureSessionId == id && ls.TeacherId == userId);

            if (lecture == null) return NotFound();

            ViewBag.IsLocked = lecture.IsLocked;
            ViewBag.LectureStatus = lecture.LectureStatus;

            // Fallback: Ensure attendance records exist if within window (in case background service is delayed)
            var now = DateTime.Now;
            if (now >= lecture.ScheduledStart.AddMinutes(1) && !lecture.IsLocked)
            {
                 bool hasAttendance = await _context.Attendances.AnyAsync(a => a.LectureSessionId == id);
                 if (!hasAttendance)
                 {
                    var studentSections = await _context.StudentSections
                        .Where(ss => ss.SectionId == lecture.SectionId)
                        .ToListAsync();

                    if (studentSections.Any())
                    {
                        var newAttendances = studentSections.Select(ss => new Attendance
                        {
                            StudentSectionId = ss.StudentSectionId,
                            LectureSessionId = id,
                            Status = "Present",
                            IsLocked = false,
                            CreatedAt = DateTime.Now
                        });
                        _context.Attendances.AddRange(newAttendances);
                        await _context.SaveChangesAsync();
                    }
                 }
            }

            // Load attendances and student names
            var attendances = await _context.Attendances
                .Where(a => a.LectureSessionId == id)
                .Include(a => a.StudentSection)
                .ThenInclude(ss => ss.Student)
                .ToListAsync();

            var vmList = attendances.Select(a => new StudentAttendanceViewModel
            {
                AttendanceId = a.AttendanceId,
                StudentSectionId = a.StudentSectionId,
                StudentId = a.StudentSection.StudentId,
                StudentName = a.StudentSection.Student != null ? $"{a.StudentSection.Student.FirstName} {a.StudentSection.Student.LastName}" : "Unknown",
                StudentEmail = a.StudentSection.Student?.Email ?? "-",
                Status = a.Status ?? "Present"
            })
            .OrderBy(x => x.StudentName)
            .ToList();

            ViewBag.Lecture = lecture;
            ViewBag.Attendances = vmList;
            return View(vmList);
        }

        // POST: Update attendance statuses (teacher marks absent)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LectureAttendance(int id, List<AttendanceUpdateDto> updates)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var lecture = await _context.LectureSessions.FirstOrDefaultAsync(ls => ls.LectureSessionId == id && ls.TeacherId == userId);
            if (lecture == null) return NotFound();

            // Enforce lock
            if (lecture.IsLocked)
            {
                TempData["ErrorMessage"] = "Attendance is locked.";
                return RedirectToAction(nameof(LectureAttendance), new { id });
            }

            // Allow saving if session is not locked, even if time window has passed.
            // This supports "Admin Unlock" and "Started within window but saved after".

            if (updates != null && updates.Any())
            {
                foreach (var u in updates)
                {
                    var att = await _context.Attendances.FindAsync(u.AttendanceId);
                    if (att == null) continue;
                    att.Status = u.IsAbsent ? "Absent" : "Present";
                    att.MarkedAt = DateTime.Now;
                    att.MarkedByTeacherId = userId;
                }
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Attendance updated successfully.";
            return RedirectToAction("Index", "Teacher");
        }

        // Export CSV report for a lecture
        [HttpGet]
        public async Task<IActionResult> ExportReport(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var lecture = await _context.LectureSessions.FirstOrDefaultAsync(ls => ls.LectureSessionId == id && ls.TeacherId == userId);
            if (lecture == null) return NotFound();

            var attendances = await _context.Attendances.Where(a => a.LectureSessionId == id).ToListAsync();
            var studentSectionIds = attendances.Select(a => a.StudentSectionId).Distinct().ToList();
            var studentSectionsMap = await _context.StudentSections.Where(ss => studentSectionIds.Contains(ss.StudentSectionId))
                .ToDictionaryAsync(ss => ss.StudentSectionId);
            var studentIds = studentSectionsMap.Values.Select(ss => ss.StudentId).Distinct().ToList();
            var usersMap = await _context.Users.Where(u => studentIds.Contains(u.UserId)).ToDictionaryAsync(u => u.UserId);

            var sb = new StringBuilder();
            sb.AppendLine("StudentId,Name,Email,Status");
            foreach (var a in attendances)
            {
                if (!studentSectionsMap.TryGetValue(a.StudentSectionId, out var ss)) continue;
                usersMap.TryGetValue(ss.StudentId, out var u);
                var name = u != null ? $"{u.FirstName} {u.LastName}" : "Unknown";
                var email = u?.Email ?? "-";
                sb.AppendLine($"\"{ss.StudentId}\",\"{name}\",\"{email}\",\"{a.Status}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = $"attendance_report_{id}_{DateTime.UtcNow:yyyyMMddHHmm}.csv";
            return File(bytes, "text/csv", fileName);
        }

        // GET: My Classes
        public async Task<IActionResult> MyClasses()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            // Get classes from TimeTable instead of TeacherCourses
            var classes = await _context.TimeTables
                .Include(tt => tt.Course)
                .Include(tt => tt.Section)
                .ThenInclude(s => s.Batch)
                .Where(tt => tt.TeacherId == userId)
                .Select(tt => new TeacherClassViewModel
                {
                    TimeTableId = tt.TimeTableId,
                    CourseName = tt.Course.CourseName,
                    CourseCode = tt.Course.CourseCode,
                    SectionName = tt.Section.SectionName,
                    BatchName = tt.Section.Batch != null ? tt.Section.Batch.BatchName : "-",
                    DayOfWeek = tt.DayOfWeek,
                    StartTime = tt.StartTime,
                    EndTime = tt.EndTime,
                    Room = tt.Room ?? "-"
                })
                .Distinct()
                .OrderBy(c => c.DayOfWeek)
                .ThenBy(c => c.StartTime)
                .ToListAsync();

            return View(classes);
        }

        // GET: All Lectures
        public async Task<IActionResult> AllLectures()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var now = DateTime.UtcNow;

            var lectures = await _context.LectureSessions
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Include(ls => ls.UnlockRequests.Where(ur => ur.Status == "Pending"))
                .Where(ls => ls.TeacherId == userId)
                .OrderByDescending(ls => ls.ScheduledStart)
                .Select(l => new LectureViewModel
                {
                    LectureSessionId = l.LectureSessionId,
                    CourseName = l.Course != null ? l.Course.CourseName : "-",
                    CourseCode = l.Course != null ? l.Course.CourseCode : "-",
                    SectionName = l.Section != null ? l.Section.SectionName : "-",
                    ScheduledStart = l.ScheduledStart,
                    ScheduledEnd = l.ScheduledEnd,
                    AttendanceEndWindow = l.AttendanceEndWindow,
                    IsOpen = !l.IsLocked,
                    Status = now > l.ScheduledEnd ? "Completed" : "Ongoing",
                    HasPendingUnlockRequest = l.UnlockRequests.Any(ur => ur.Status == "Pending"),
                    UnlockRequestId = l.UnlockRequests.Where(ur => ur.Status == "Pending").Select(ur => (int?)ur.UnlockRequestId).FirstOrDefault(),
                    IsLockedByTime = now > l.ScheduledStart.AddMinutes(10)
                })
                .ToListAsync();

            return View(lectures);
        }

        // POST: Request Unlock for Attendance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestAttendanceUnlock(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var lectureSession = await _context.LectureSessions.FindAsync(id);
            if (lectureSession == null) return NotFound();

            // Check if teacher owns this lecture
            if (lectureSession.TeacherId != userId)
                return Forbid();

            // Check if unlock request already exists
            var existingRequest = await _context.AttendanceUnlockRequests
                .Where(ur => ur.LectureSessionId == id && ur.Status == "Pending")
                .FirstOrDefaultAsync();

            if (existingRequest != null)
            {
                TempData["Message"] = "An unlock request for this lecture is already pending admin approval.";
                return RedirectToAction(nameof(AllLectures));
            }

            // Create unlock request
            var unlockRequest = new AttendanceUnlockRequest
            {
                LectureSessionId = id,
                RequestedByTeacherId = userId,
                RequestedAt = DateTime.UtcNow,
                Status = "Pending"
            };

            _context.AttendanceUnlockRequests.Add(unlockRequest);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Unlock request sent to admin. Awaiting approval.";
            return RedirectToAction(nameof(AllLectures));
        }

        // GET: Profile edit
        public async Task<IActionResult> Profile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null) return RedirectToAction("Login", "Account");
            int userId = int.Parse(userIdClaim);

            var teacher = await _context.Users.FindAsync(userId);
            if (teacher == null) return NotFound();

            var model = new ProfileViewModel
            {
                UserId = teacher.UserId,
                FirstName = teacher.FirstName,
                LastName = teacher.LastName,
                Email = teacher.Email
            };

            return View(model);
        }

        // POST: Profile edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _context.Users.FindAsync(model.UserId);
            if (user == null) return NotFound();

            if (user.Email != model.Email && await _context.Users.AnyAsync(u => u.Email == model.Email && u.UserId != model.UserId))
            {
                ModelState.AddModelError(nameof(model.Email), "Email already in use.");
            }

            if (!ModelState.IsValid) return View(model);

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Email = model.Email;

            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Profile updated.";
            return RedirectToAction(nameof(Profile));
        }
    }

    // --- small DTO / view models (placed in same file for simplicity) ---
    public class LectureViewModel
    {
        public int LectureSessionId { get; set; }
        public string CourseName { get; set; } = "";
        public string CourseCode { get; set; } = "";
        public string SectionName { get; set; } = "";
        public DateTime ScheduledStart { get; set; }
        public DateTime ScheduledEnd { get; set; }
        public DateTime? AttendanceEndWindow { get; set; }
        public bool IsOpen { get; set; }
        public bool HasAttendance { get; set; }
        public string Status { get; set; } = "";
        public bool HasPendingUnlockRequest { get; set; }
        public int? UnlockRequestId { get; set; }
        public bool IsLockedByTime { get; set; }
    }

    public class StudentAttendanceViewModel
    {
        public int AttendanceId { get; set; }
        public int StudentSectionId { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; } = "";
        public string StudentEmail { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class AttendanceUpdateDto
    {
        public int AttendanceId { get; set; }
        public bool IsAbsent { get; set; }
    }

    public class ProfileViewModel
    {
        public int UserId { get; set; }

        public string FirstName { get; set; } = "";

        public string LastName { get; set; } = "";

        public string Email { get; set; } = "";
    }

    public class TeacherClassViewModel
    {
        public int TimeTableId { get; set; }
        public string CourseName { get; set; } = "";
        public string CourseCode { get; set; } = "";
        public string SectionName { get; set; } = "";
        public string BatchName { get; set; } = "";
        public string DayOfWeek { get; set; } = "";
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public string Room { get; set; } = "-";
    }
}
