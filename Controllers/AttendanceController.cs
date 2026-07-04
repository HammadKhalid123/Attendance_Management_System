using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AttendanceManagementSystem.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.IO;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AttendanceController : Controller
    {
        private readonly AppDbContext _context;

        public AttendanceController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Attendance - Session-wise summary view
        public async Task<IActionResult> Index()
        {
            var sessionsWithAttendance = await _context.LectureSessions
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Include(ls => ls.Teacher)
                .Include(ls => ls.Attendances)
                    .ThenInclude(a => a.StudentSection)
                        .ThenInclude(ss => ss.Student)
                .Include(ls => ls.Attendances)
                    .ThenInclude(a => a.MarkedByTeacher)
                .OrderByDescending(ls => ls.LectureDate)
                    .ThenByDescending(ls => ls.ScheduledStart)
                .ToListAsync();

            var summaries = new List<SessionAttendanceSummary>();

            foreach (var session in sessionsWithAttendance)
            {
                var attendances = session.Attendances.ToList();
                var summary = new SessionAttendanceSummary
                {
                    LectureSessionId = session.LectureSessionId,
                    LectureDate = session.LectureDate,
                    ScheduledStart = session.ScheduledStart,
                    ScheduledEnd = session.ScheduledEnd,
                    CourseName = session.Course?.CourseName ?? "Unknown Course",
                    SectionName = session.Section?.SectionName ?? "Unknown Section",
                    TeacherName = $"{session.Teacher?.FirstName} {session.Teacher?.LastName}",
                    TotalStudents = attendances.Count,
                    TotalPresent = attendances.Count(a => a.Status == "Present"),
                    TotalAbsent = attendances.Count(a => a.Status == "Absent"),
                    TotalLeave = attendances.Count(a => a.Status == "Leave"),
                    IsLocked = session.IsLocked,
                    LockedBy = session.LockedBy,
                    LockedAt = session.LockedAt,
                    AttendanceDetails = attendances.Select(a => new SessionAttendanceDetail
                    {
                        AttendanceId = a.AttendanceId,
                        StudentName = $"{a.StudentSection?.Student?.FirstName} {a.StudentSection?.Student?.LastName}",
                        Status = a.Status,
                        MarkedByTeacherName = a.MarkedByTeacher != null ? $"{a.MarkedByTeacher.FirstName} {a.MarkedByTeacher.LastName}" : null,
                        MarkedAt = a.MarkedAt,
                        IsLocked = a.IsLocked
                    }).ToList()
                };

                summaries.Add(summary);
            }

            return View(summaries);
        }

        // GET: Attendance/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var attendance = await _context.Attendances
                .Include(a => a.LectureSession)
                .Include(a => a.MarkedByTeacher)
                .Include(a => a.StudentSection)
                .Include(a => a.UnlockedByAdmin)
                .FirstOrDefaultAsync(m => m.AttendanceId == id);
            if (attendance == null)
            {
                return NotFound();
            }

            return View(attendance);
        }

        // GET: Attendance/SessionDetails/5 - Show all students for a session
        public async Task<IActionResult> SessionDetails(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var session = await _context.LectureSessions
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Include(ls => ls.Teacher)
                .Include(ls => ls.Attendances)
                    .ThenInclude(a => a.StudentSection)
                        .ThenInclude(ss => ss.Student)
                .Include(ls => ls.Attendances)
                    .ThenInclude(a => a.MarkedByTeacher)
                .FirstOrDefaultAsync(m => m.LectureSessionId == id);

            if (session == null)
            {
                return NotFound();
            }

            var summary = new SessionAttendanceSummary
            {
                LectureSessionId = session.LectureSessionId,
                LectureDate = session.LectureDate,
                ScheduledStart = session.ScheduledStart,
                ScheduledEnd = session.ScheduledEnd,
                CourseName = session.Course?.CourseName ?? "Unknown Course",
                SectionName = session.Section?.SectionName ?? "Unknown Section",
                TeacherName = $"{session.Teacher?.FirstName} {session.Teacher?.LastName}",
                TotalStudents = session.Attendances.Count,
                TotalPresent = session.Attendances.Count(a => a.Status == "Present"),
                TotalAbsent = session.Attendances.Count(a => a.Status == "Absent"),
                TotalLeave = session.Attendances.Count(a => a.Status == "Leave"),
                IsLocked = session.IsLocked,
                LockedBy = session.LockedBy,
                LockedAt = session.LockedAt,
                AttendanceDetails = session.Attendances.Select(a => new SessionAttendanceDetail
                {
                    AttendanceId = a.AttendanceId,
                    StudentName = $"{a.StudentSection?.Student?.FirstName} {a.StudentSection?.Student?.LastName}",
                    Status = a.Status,
                    MarkedByTeacherName = a.MarkedByTeacher != null ? $"{a.MarkedByTeacher.FirstName} {a.MarkedByTeacher.LastName}" : null,
                    MarkedAt = a.MarkedAt,
                    IsLocked = a.IsLocked
                }).OrderBy(ad => ad.StudentName).ToList()
            };

            return View(summary);
        }

        // GET: Attendance/ExportPDF/5 - Export session attendance as PDF
        public async Task<IActionResult> ExportPDF(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var session = await _context.LectureSessions
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Include(ls => ls.Teacher)
                .Include(ls => ls.Attendances)
                    .ThenInclude(a => a.StudentSection)
                        .ThenInclude(ss => ss.Student)
                .Include(ls => ls.Attendances)
                    .ThenInclude(a => a.MarkedByTeacher)
                .FirstOrDefaultAsync(m => m.LectureSessionId == id);

            if (session == null)
            {
                return NotFound();
            }

            try
            {
                // Create PDF Document
                var memoryStream = new MemoryStream();
                Document doc = new Document(PageSize.A4, 25, 25, 30, 30);
                PdfWriter writer = PdfWriter.GetInstance(doc, memoryStream);
                writer.CloseStream = false;
                doc.Open();

                // Add title
                var titleFont = FontFactory.GetFont("Helvetica", 18, Font.BOLD);
                doc.Add(new Paragraph("ATTENDANCE REPORT", titleFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 20
                });

                // Add session info
                var infoFont = FontFactory.GetFont("Helvetica", 11, Font.NORMAL);
                doc.Add(new Paragraph($"Session: #{session.LectureSessionId}", infoFont));
                doc.Add(new Paragraph($"Date: {session.LectureDate.ToString("MMM dd, yyyy")} | Time: {session.ScheduledStart.ToString("hh:mm tt")} - {session.ScheduledEnd.ToString("hh:mm tt")}", infoFont));
                doc.Add(new Paragraph($"Course: {session.Course?.CourseName ?? "Unknown"}", infoFont));
                doc.Add(new Paragraph($"Section: {session.Section?.SectionName ?? "Unknown"}", infoFont));
                doc.Add(new Paragraph($"Marked By: {session.Teacher?.FirstName} {session.Teacher?.LastName}", infoFont));
                doc.Add(new Paragraph(" "));

                // Add summary stats
                var summaryFont = FontFactory.GetFont("Helvetica", 11, Font.BOLD);
                doc.Add(new Paragraph("SUMMARY", summaryFont));
                doc.Add(new Paragraph($"Total Students: {session.Attendances.Count}", infoFont));
                doc.Add(new Paragraph($"Present: {session.Attendances.Count(a => a.Status == "Present")}", infoFont));
                doc.Add(new Paragraph($"Absent: {session.Attendances.Count(a => a.Status == "Absent")}", infoFont));
                doc.Add(new Paragraph($"Leave: {session.Attendances.Count(a => a.Status == "Leave")}", infoFont));
                doc.Add(new Paragraph(" "));

                // Add separator
                doc.Add(new Paragraph("------------------------------------------------------------------------", infoFont));
                doc.Add(new Paragraph("Student Name | Status", infoFont));
                doc.Add(new Paragraph("------------------------------------------------------------------------", infoFont));
                doc.Add(new Paragraph(" "));

                // Add student details
                var studentFont = FontFactory.GetFont("Helvetica", 10, Font.NORMAL);
                var attendances = session.Attendances.OrderBy(a => a.StudentSection?.Student?.FirstName).ToList();
                
                foreach (var attendance in attendances)
                {
                    var firstName = attendance.StudentSection?.Student?.FirstName ?? "";
                    var lastName = attendance.StudentSection?.Student?.LastName ?? "";
                    var studentName = $"{firstName} {lastName}".Trim();
                    var status = attendance.Status ?? "Unknown";
                    doc.Add(new Paragraph($"{studentName,-30} | {status}", studentFont));
                }

                doc.Close();
                writer.Close();
                memoryStream.Position = 0;

                byte[] bytes = memoryStream.ToArray();
                memoryStream.Close();

                // Set response headers for download
                string filename = $"Attendance_Session_{id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                
                return File(bytes, "application/pdf", filename);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error generating PDF: {ex.Message}";
                return RedirectToAction(nameof(SessionDetails), new { id });
            }
        }

        // GET: Attendance/Create
        public IActionResult Create()
        {
            var lectureSessions = _context.LectureSessions
                .AsNoTracking()
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Select(ls => new
                {
                    ls.LectureSessionId,
                    DisplayName = ls.LectureDate.ToString("yyyy-MM-dd") + " | " + ls.Course.CourseName + " | " + ls.Section.SectionName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var users = _context.Users
                .AsNoTracking()
                .Select(u => new
                {
                    u.UserId,
                    FullName = u.FirstName + " " + u.LastName
                })
                .OrderBy(x => x.FullName)
                .ToList();

            var studentSections = _context.StudentSections
                .AsNoTracking()
                .Include(ss => ss.Student)
                .Include(ss => ss.Section)
                    .ThenInclude(s => s.Batch)
                .Select(ss => new
                {
                    ss.StudentSectionId,
                    DisplayName = ss.Student.FirstName + " " + ss.Student.LastName + " | " + ss.Section.SectionName + " (" + ss.Section.Batch.BatchName + ")"
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["LectureSessionId"] = new SelectList(lectureSessions, "LectureSessionId", "DisplayName");
            ViewData["MarkedByTeacherId"] = new SelectList(users, "UserId", "FullName");
            ViewData["StudentSectionId"] = new SelectList(studentSections, "StudentSectionId", "DisplayName");
            ViewData["UnlockedByAdminId"] = new SelectList(users, "UserId", "FullName");
            return View();
        }

        // POST: Attendance/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AttendanceId,StudentSectionId,LectureSessionId,Status,MarkedByTeacherId,MarkedAt,IsLocked,UnlockedByAdminId,UnlockReason,CreatedAt")] Attendance attendance)
        {
            if (ModelState.IsValid)
            {
                _context.Add(attendance);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            var lectureSessions = _context.LectureSessions
                .AsNoTracking()
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Select(ls => new
                {
                    ls.LectureSessionId,
                    DisplayName = ls.LectureDate.ToString("yyyy-MM-dd") + " | " + ls.Course.CourseName + " | " + ls.Section.SectionName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var users = _context.Users
                .AsNoTracking()
                .Select(u => new
                {
                    u.UserId,
                    FullName = u.FirstName + " " + u.LastName
                })
                .OrderBy(x => x.FullName)
                .ToList();

            var studentSections = _context.StudentSections
                .AsNoTracking()
                .Include(ss => ss.Student)
                .Include(ss => ss.Section)
                    .ThenInclude(s => s.Batch)
                .Select(ss => new
                {
                    ss.StudentSectionId,
                    DisplayName = ss.Student.FirstName + " " + ss.Student.LastName + " | " + ss.Section.SectionName + " (" + ss.Section.Batch.BatchName + ")"
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["LectureSessionId"] = new SelectList(lectureSessions, "LectureSessionId", "DisplayName", attendance.LectureSessionId);
            ViewData["MarkedByTeacherId"] = new SelectList(users, "UserId", "FullName", attendance.MarkedByTeacherId);
            ViewData["StudentSectionId"] = new SelectList(studentSections, "StudentSectionId", "DisplayName", attendance.StudentSectionId);
            ViewData["UnlockedByAdminId"] = new SelectList(users, "UserId", "FullName", attendance.UnlockedByAdminId);
            return View(attendance);
        }

        // GET: Attendance/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var attendance = await _context.Attendances.FindAsync(id);
            if (attendance == null)
            {
                return NotFound();
            }

            var lectureSessions = _context.LectureSessions
                .AsNoTracking()
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Select(ls => new
                {
                    ls.LectureSessionId,
                    DisplayName = ls.LectureDate.ToString("yyyy-MM-dd") + " | " + ls.Course.CourseName + " | " + ls.Section.SectionName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var users = _context.Users
                .AsNoTracking()
                .Select(u => new
                {
                    u.UserId,
                    FullName = u.FirstName + " " + u.LastName
                })
                .OrderBy(x => x.FullName)
                .ToList();

            var studentSections = _context.StudentSections
                .AsNoTracking()
                .Include(ss => ss.Student)
                .Include(ss => ss.Section)
                    .ThenInclude(s => s.Batch)
                .Select(ss => new
                {
                    ss.StudentSectionId,
                    DisplayName = ss.Student.FirstName + " " + ss.Student.LastName + " | " + ss.Section.SectionName + " (" + ss.Section.Batch.BatchName + ")"
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["LectureSessionId"] = new SelectList(lectureSessions, "LectureSessionId", "DisplayName", attendance.LectureSessionId);
            ViewData["MarkedByTeacherId"] = new SelectList(users, "UserId", "FullName", attendance.MarkedByTeacherId);
            ViewData["StudentSectionId"] = new SelectList(studentSections, "StudentSectionId", "DisplayName", attendance.StudentSectionId);
            ViewData["UnlockedByAdminId"] = new SelectList(users, "UserId", "FullName", attendance.UnlockedByAdminId);
            return View(attendance);
        }

        // POST: Attendance/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("AttendanceId,StudentSectionId,LectureSessionId,Status,MarkedByTeacherId,MarkedAt,IsLocked,UnlockedByAdminId,UnlockReason,CreatedAt")] Attendance attendance)
        {
            if (id != attendance.AttendanceId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(attendance);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AttendanceExists(attendance.AttendanceId))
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

            var lectureSessions = _context.LectureSessions
                .AsNoTracking()
                .Include(ls => ls.Course)
                .Include(ls => ls.Section)
                .Select(ls => new
                {
                    ls.LectureSessionId,
                    DisplayName = ls.LectureDate.ToString("yyyy-MM-dd") + " | " + ls.Course.CourseName + " | " + ls.Section.SectionName
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            var users = _context.Users
                .AsNoTracking()
                .Select(u => new
                {
                    u.UserId,
                    FullName = u.FirstName + " " + u.LastName
                })
                .OrderBy(x => x.FullName)
                .ToList();

            var studentSections = _context.StudentSections
                .AsNoTracking()
                .Include(ss => ss.Student)
                .Include(ss => ss.Section)
                    .ThenInclude(s => s.Batch)
                .Select(ss => new
                {
                    ss.StudentSectionId,
                    DisplayName = ss.Student.FirstName + " " + ss.Student.LastName + " | " + ss.Section.SectionName + " (" + ss.Section.Batch.BatchName + ")"
                })
                .OrderBy(x => x.DisplayName)
                .ToList();

            ViewData["LectureSessionId"] = new SelectList(lectureSessions, "LectureSessionId", "DisplayName", attendance.LectureSessionId);
            ViewData["MarkedByTeacherId"] = new SelectList(users, "UserId", "FullName", attendance.MarkedByTeacherId);
            ViewData["StudentSectionId"] = new SelectList(studentSections, "StudentSectionId", "DisplayName", attendance.StudentSectionId);
            ViewData["UnlockedByAdminId"] = new SelectList(users, "UserId", "FullName", attendance.UnlockedByAdminId);
            return View(attendance);
        }

        // GET: Attendance/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var attendance = await _context.Attendances
                .Include(a => a.LectureSession)
                .Include(a => a.MarkedByTeacher)
                .Include(a => a.StudentSection)
                .Include(a => a.UnlockedByAdmin)
                .FirstOrDefaultAsync(m => m.AttendanceId == id);
            if (attendance == null)
            {
                return NotFound();
            }

            return View(attendance);
        }

        // POST: Attendance/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var attendance = await _context.Attendances.FindAsync(id);
            if (attendance != null)
            {
                _context.Attendances.Remove(attendance);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool AttendanceExists(int id)
        {
            return _context.Attendances.Any(e => e.AttendanceId == id);
        }
    }
}
