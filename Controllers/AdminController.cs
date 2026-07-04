using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using AttendanceManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var userName = User.FindFirst(ClaimTypes.Name)?.Value;
            ViewBag.UserName = userName;
            
            // Fetch statistics for dashboard
            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.TotalCourses = _context.Courses.Count();
            ViewBag.TotalStudents = _context.Users.Count(u => u.Role != null && u.Role.RoleName == "Student");
            ViewBag.TotalTeachers = _context.Users.Count(u => u.Role != null && u.Role.RoleName == "Teacher");
            ViewBag.TotalBatches = _context.Batches.Count();
            ViewBag.TotalSections = _context.Sections.Count();
            
            return View();
        }

        public IActionResult Dashboard()
        {
            return View();
        }

        // GET: Unlock Requests Management
        public async Task<IActionResult> UnlockRequests()
        {
            var requests = await _context.AttendanceUnlockRequests
                .Include(ur => ur.LectureSession)
                .ThenInclude(ls => ls.Course)
                .Include(ur => ur.LectureSession)
                .ThenInclude(ls => ls.Section)
                .Include(ur => ur.RequestedByTeacher)
                .Where(ur => ur.Status == "Pending")
                .OrderByDescending(ur => ur.RequestedAt)
                .ToListAsync();

            return View(requests);
        }

        // POST: Approve Unlock Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveUnlock(int requestId)
        {
            var adminIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (adminIdClaim == null) return Unauthorized();
            int adminId = int.Parse(adminIdClaim);

            var unlockRequest = await _context.AttendanceUnlockRequests
                .Include(ur => ur.LectureSession)
                .FirstOrDefaultAsync(ur => ur.UnlockRequestId == requestId);

            if (unlockRequest == null) return NotFound();

            // Update unlock request status
            unlockRequest.Status = "Approved";
            unlockRequest.ApprovedByAdminId = adminId;
            unlockRequest.ApprovedAt = DateTime.UtcNow;

            // Unlock the lecture
            var lecture = unlockRequest.LectureSession;
            lecture.IsLocked = false;
            lecture.LockedBy = null;
            lecture.LockedAt = null;

            _context.Update(unlockRequest);
            _context.Update(lecture);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Unlock request approved. Attendance is now unlocked.";
            return RedirectToAction(nameof(UnlockRequests));
        }

        // POST: Reject Unlock Request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectUnlock(int requestId)
        {
            var adminIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (adminIdClaim == null) return Unauthorized();
            int adminId = int.Parse(adminIdClaim);

            var unlockRequest = await _context.AttendanceUnlockRequests
                .FirstOrDefaultAsync(ur => ur.UnlockRequestId == requestId);

            if (unlockRequest == null) return NotFound();

            unlockRequest.Status = "Rejected";
            unlockRequest.ApprovedByAdminId = adminId;
            unlockRequest.ApprovedAt = DateTime.UtcNow;

            _context.Update(unlockRequest);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Unlock request has been rejected.";
            return RedirectToAction(nameof(UnlockRequests));
        }
    }
}
