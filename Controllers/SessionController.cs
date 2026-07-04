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
    [Authorize(Roles = "Admin,Teacher")]
    public class SessionController : Controller
    {
        private readonly AppDbContext _context;

        public SessionController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Session
        
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.LectureSessions
                .Include(l => l.Course)
                .Include(l => l.Section)
                .Include(l => l.Teacher)
                .Include(l => l.TimeTable)
                .Include(l => l.UnlockRequests);
            var sessions = await appDbContext.ToListAsync();
            
            // Filter unlock requests client-side to show only pending ones
            foreach (var session in sessions)
            {
                session.UnlockRequests = session.UnlockRequests
                    .Where(ur => ur.Status == "Pending")
                    .ToList();
            }
            
            return View(sessions);
        }

        // GET: Session/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lectureSession = await _context.LectureSessions
                .Include(l => l.Course)
                .Include(l => l.Section)
                .Include(l => l.Teacher)
                .Include(l => l.TimeTable)
                .FirstOrDefaultAsync(m => m.LectureSessionId == id);
            if (lectureSession == null)
            {
                return NotFound();
            }

            return View(lectureSession);
        }

        // GET: Session/Create
        public IActionResult Create()
        {
            var courses = _context.Courses
                .AsNoTracking()
                .Select(c => new { c.CourseId, DisplayName = c.CourseCode + " - " + c.CourseName })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var teachers = _context.Users
                .AsNoTracking()
                .Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName })
                .OrderBy(x => x.FullName)
                .ToList();

            var timetables = _context.TimeTables
                .AsNoTracking()
                .Include(t => t.Course)
                .Include(t => t.Section)
                .Include(t => t.Teacher)
                .ToList() // Fetch data into memory first
                .Select(t => new
                {
                    t.TimeTableId,
                    DisplayName = t.DayOfWeek + " " + t.StartTime.ToString("HH:mm") + "-" + t.EndTime.ToString("HH:mm") +
                                  " | " + t.Course.CourseCode +
                                  " | " + t.Section.SectionName +
                                  " | " + t.Teacher.FirstName + " " + t.Teacher.LastName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["CourseId"] = new SelectList(courses, "CourseId", "DisplayName");
            ViewData["SectionId"] = new SelectList(sections, "SectionId", "DisplayName");
            ViewData["TeacherId"] = new SelectList(teachers, "UserId", "FullName");
            ViewData["TimeTableId"] = new SelectList(timetables, "TimeTableId", "DisplayName");
            return View();
        }

        // POST: Session/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("LectureSessionId,TimeTableId,SectionId,CourseId,TeacherId,LectureDate,ScheduledStart,ScheduledEnd,AttendanceWindowMinutes,AttendanceStartWindow,AttendanceEndWindow")] LectureSession lectureSession)
        {
            // Auto-set fields
            lectureSession.LectureStatus = "Scheduled";
            lectureSession.IsLocked = false;
            lectureSession.LockedBy = null;
            lectureSession.LockedAt = null;
            lectureSession.CreatedAt = DateTime.Now;
            if (lectureSession.AttendanceWindowMinutes <= 0) lectureSession.AttendanceWindowMinutes = 10;

            // Remove validation errors for auto-set fields
            ModelState.Remove(nameof(lectureSession.LectureStatus));
            ModelState.Remove(nameof(lectureSession.IsLocked));
            ModelState.Remove(nameof(lectureSession.LockedBy));
            ModelState.Remove(nameof(lectureSession.LockedAt));
            ModelState.Remove(nameof(lectureSession.CreatedAt));

            // Remove validation errors for navigation properties (populated by EF Core, not form)
            ModelState.Remove(nameof(lectureSession.Course));
            ModelState.Remove(nameof(lectureSession.Section));
            ModelState.Remove(nameof(lectureSession.Teacher));
            ModelState.Remove(nameof(lectureSession.TimeTable));

            // Fix ScheduledStart and ScheduledEnd to use the correct LectureDate
            // The model binder might use the current date or min value for the date part when binding time inputs.
            if (lectureSession.LectureDate != default)
            {
                var date = lectureSession.LectureDate.ToDateTime(TimeOnly.MinValue);
                lectureSession.ScheduledStart = date.Add(lectureSession.ScheduledStart.TimeOfDay);
                lectureSession.ScheduledEnd = date.Add(lectureSession.ScheduledEnd.TimeOfDay);
            }

            if (ModelState.IsValid)
            {
                _context.Add(lectureSession);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Lecture session created successfully.";
                return RedirectToAction("Index", "Teacher");
            }

            var courses = _context.Courses
                .AsNoTracking()
                .Select(c => new { c.CourseId, DisplayName = c.CourseCode + " - " + c.CourseName })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var teachers = _context.Users
                .AsNoTracking()
                .Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName })
                .OrderBy(x => x.FullName)
                .ToList();

            var timetables = _context.TimeTables
                .AsNoTracking()
                .Include(t => t.Course)
                .Include(t => t.Section)
                .Include(t => t.Teacher)
                .ToList()
                .Select(t => new
                {
                    t.TimeTableId,
                    DisplayName = t.DayOfWeek + " " + t.StartTime.ToString("HH:mm") + "-" + t.EndTime.ToString("HH:mm") +
                                  " | " + t.Course.CourseCode +
                                  " | " + t.Section.SectionName +
                                  " | " + t.Teacher.FirstName + " " + t.Teacher.LastName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["CourseId"] = new SelectList(courses, "CourseId", "DisplayName", lectureSession.CourseId);
            ViewData["SectionId"] = new SelectList(sections, "SectionId", "DisplayName", lectureSession.SectionId);
            ViewData["TeacherId"] = new SelectList(teachers, "UserId", "FullName", lectureSession.TeacherId);
            ViewData["TimeTableId"] = new SelectList(timetables, "TimeTableId", "DisplayName", lectureSession.TimeTableId);
            return View(lectureSession);
        }

        // GET: Session/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lectureSession = await _context.LectureSessions.FindAsync(id);
            if (lectureSession == null)
            {
                return NotFound();
            }

            var courses = _context.Courses
                .AsNoTracking()
                .Select(c => new { c.CourseId, DisplayName = c.CourseCode + " - " + c.CourseName })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var teachers = _context.Users
                .AsNoTracking()
                .Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName })
                .OrderBy(x => x.FullName)
                .ToList();

            var timetables = _context.TimeTables
                .AsNoTracking()
                .Include(t => t.Course)
                .Include(t => t.Section)
                .Include(t => t.Teacher)
                .ToList()
                .Select(t => new
                {
                    t.TimeTableId,
                    DisplayName = t.DayOfWeek + " " + t.StartTime.ToString("HH:mm") + "-" + t.EndTime.ToString("HH:mm") +
                                  " | " + t.Course.CourseCode +
                                  " | " + t.Section.SectionName +
                                  " | " + t.Teacher.FirstName + " " + t.Teacher.LastName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["CourseId"] = new SelectList(courses, "CourseId", "DisplayName", lectureSession.CourseId);
            ViewData["SectionId"] = new SelectList(sections, "SectionId", "DisplayName", lectureSession.SectionId);
            ViewData["TeacherId"] = new SelectList(teachers, "UserId", "FullName", lectureSession.TeacherId);
            ViewData["TimeTableId"] = new SelectList(timetables, "TimeTableId", "DisplayName", lectureSession.TimeTableId);
            return View(lectureSession);
        }

        // POST: Session/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("LectureSessionId,TimeTableId,SectionId,CourseId,TeacherId,LectureDate,ScheduledStart,ScheduledEnd,AttendanceWindowMinutes,AttendanceStartWindow,AttendanceEndWindow,LectureStatus,IsLocked,LockedBy,LockedAt,CreatedAt")] LectureSession lectureSession)
        {
            if (id != lectureSession.LectureSessionId)
            {
                return NotFound();
            }

            // Remove validation errors for navigation properties
            ModelState.Remove(nameof(lectureSession.Course));
            ModelState.Remove(nameof(lectureSession.Section));
            ModelState.Remove(nameof(lectureSession.Teacher));
            ModelState.Remove(nameof(lectureSession.TimeTable));

            // Fix ScheduledStart and ScheduledEnd to use the correct LectureDate
            if (lectureSession.LectureDate != default)
            {
                var date = lectureSession.LectureDate.ToDateTime(TimeOnly.MinValue);
                lectureSession.ScheduledStart = date.Add(lectureSession.ScheduledStart.TimeOfDay);
                lectureSession.ScheduledEnd = date.Add(lectureSession.ScheduledEnd.TimeOfDay);
            }

            // Logic to handle manual unlock by Admin
            var originalSession = await _context.LectureSessions.AsNoTracking().FirstOrDefaultAsync(s => s.LectureSessionId == id);
            if (originalSession != null)
            {
                // If Admin is unlocking (changing IsLocked from true to false)
                if (originalSession.IsLocked && !lectureSession.IsLocked)
                {
                    // Set to end of the day to prevent auto-locking for the rest of the day (effectively "Never" for this daily session)
                    // This ensures the background service sees the window as "open" until the day ends.
                    lectureSession.AttendanceEndWindow = lectureSession.ScheduledStart.Date.AddDays(1).AddSeconds(-1);
                    
                    // Force status to Ongoing
                    lectureSession.LectureStatus = "Ongoing";
                    
                    // Clear lock metadata
                    lectureSession.LockedBy = null;
                    // Do not clear LockedAt so we can detect manual unlock in background service
                    // lectureSession.LockedAt = null;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lectureSession);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LectureSessionExists(lectureSession.LectureSessionId))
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

            var courses = _context.Courses
                .AsNoTracking()
                .Select(c => new { c.CourseId, DisplayName = c.CourseCode + " - " + c.CourseName })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var sections = _context.Sections
                .AsNoTracking()
                .Include(s => s.Batch)
                .Select(s => new { s.SectionId, DisplayName = s.SectionName + " (" + s.Batch.BatchName + ")" })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var teachers = _context.Users
                .AsNoTracking()
                .Select(u => new { u.UserId, FullName = u.FirstName + " " + u.LastName })
                .OrderBy(x => x.FullName)
                .ToList();

            var timetables = _context.TimeTables
                .AsNoTracking()
                .Include(t => t.Course)
                .Include(t => t.Section)
                .Include(t => t.Teacher)
                .ToList()
                .Select(t => new
                {
                    t.TimeTableId,
                    DisplayName = t.DayOfWeek + " " + t.StartTime.ToString("HH:mm") + "-" + t.EndTime.ToString("HH:mm") +
                                  " | " + t.Course.CourseCode +
                                  " | " + t.Section.SectionName +
                                  " | " + t.Teacher.FirstName + " " + t.Teacher.LastName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["CourseId"] = new SelectList(courses, "CourseId", "DisplayName", lectureSession.CourseId);
            ViewData["SectionId"] = new SelectList(sections, "SectionId", "DisplayName", lectureSession.SectionId);
            ViewData["TeacherId"] = new SelectList(teachers, "UserId", "FullName", lectureSession.TeacherId);
            ViewData["TimeTableId"] = new SelectList(timetables, "TimeTableId", "DisplayName", lectureSession.TimeTableId);
            return View(lectureSession);
        }

        // GET: Session/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lectureSession = await _context.LectureSessions
                .Include(l => l.Course)
                .Include(l => l.Section)
                .Include(l => l.Teacher)
                .Include(l => l.TimeTable)
                .FirstOrDefaultAsync(m => m.LectureSessionId == id);
            if (lectureSession == null)
            {
                return NotFound();
            }

            return View(lectureSession);
        }

        // POST: Session/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lectureSession = await _context.LectureSessions.FindAsync(id);
            if (lectureSession != null)
            {
                // First, delete all related unlock requests
                var unlockRequests = _context.AttendanceUnlockRequests
                    .Where(ur => ur.LectureSessionId == id);
                _context.AttendanceUnlockRequests.RemoveRange(unlockRequests);

                // Then, delete all related attendance records
                var attendances = _context.Attendances
                    .Where(a => a.LectureSessionId == id);
                _context.Attendances.RemoveRange(attendances);

                // Finally, delete the lecture session
                _context.LectureSessions.Remove(lectureSession);
                
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Lecture session and all related records deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Lecture session not found.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool LectureSessionExists(int id)
        {
            return _context.LectureSessions.Any(e => e.LectureSessionId == id);
        }
    }
}
