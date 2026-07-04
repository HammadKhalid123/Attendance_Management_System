using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AttendanceManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace AttendanceManagementSystem.Services
{
    public class LectureBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<LectureBackgroundService> _logger;

        public LectureBackgroundService(IServiceProvider serviceProvider, ILogger<LectureBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("LectureBackgroundService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await GenerateDailyLecturesAsync();
                    await UpdateLectureStatusesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in LectureBackgroundService");
                }

                // Run every minute to ensure timely status updates
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        private async Task GenerateDailyLecturesAsync()
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var today = DateOnly.FromDateTime(DateTime.Now);
                var dayOfWeek = DateTime.Now.DayOfWeek.ToString(); // "Monday", etc.

                // 1. Get all TimeTable entries for today
                var timetables = await context.TimeTables
                    .Where(t => t.DayOfWeek == dayOfWeek)
                    .ToListAsync();

                foreach (var tt in timetables)
                {
                    // 2. Check if session already exists for today
                    bool exists = await context.LectureSessions
                        .AnyAsync(ls => ls.TimeTableId == tt.TimeTableId && ls.LectureDate == today);

                    if (!exists)
                    {
                        var scheduledStart = DateTime.Today.Add(tt.StartTime.ToTimeSpan());
                        var scheduledEnd = DateTime.Today.Add(tt.EndTime.ToTimeSpan());
                        var attendanceWindowMinutes = 10; // Default

                        var session = new LectureSession
                        {
                            TimeTableId = tt.TimeTableId,
                            CourseId = tt.CourseId,
                            SectionId = tt.SectionId,
                            TeacherId = tt.TeacherId,
                            LectureDate = today,
                            ScheduledStart = scheduledStart,
                            ScheduledEnd = scheduledEnd,
                            AttendanceWindowMinutes = attendanceWindowMinutes,
                            LectureStatus = "Scheduled",
                            IsLocked = false,
                            AttendanceStartWindow = scheduledStart.AddMinutes(1),
                            AttendanceEndWindow = scheduledStart.AddMinutes(1 + attendanceWindowMinutes),
                            CreatedAt = DateTime.Now
                        };

                        context.LectureSessions.Add(session);
                        _logger.LogInformation($"Generated session for TimeTable {tt.TimeTableId} on {today}");
                    }
                }
                await context.SaveChangesAsync();
            }
        }

        private async Task UpdateLectureStatusesAsync()
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTime.Now;
                var today = DateOnly.FromDateTime(now);

                // Get sessions for today that are not locked
                var sessions = await context.LectureSessions
                    .Where(ls => ls.LectureDate == today && !ls.IsLocked)
                    .ToListAsync();

                foreach (var session in sessions)
                {
                    // Ensure windows are set (fallback for existing sessions or if null)
                    if (session.AttendanceStartWindow == null)
                    {
                        session.AttendanceStartWindow = session.ScheduledStart.AddMinutes(1);
                    }
                    
                    if (session.AttendanceEndWindow == null)
                    {
                        session.AttendanceEndWindow = session.AttendanceStartWindow.Value.AddMinutes(session.AttendanceWindowMinutes);
                    }

                    var windowStart = session.AttendanceStartWindow.Value;
                    var windowEnd = session.AttendanceEndWindow.Value;

                    // 1. Status: Scheduled -> Ongoing (1 min after start)
                    if (now >= windowStart && now < windowEnd)
                    {
                        if (session.LectureStatus != "Ongoing")
                        {
                            session.LectureStatus = "Ongoing";
                            await EnsureAttendanceRecords(context, session);
                        }
                    }
                    // 2. Locking: After window closes
                    else if (now >= windowEnd)
                    {
                        // Only lock if session was not manually unlocked (indicated by LockedAt being set but IsLocked being false)
                        if (!session.IsLocked && session.LockedAt == null)
                        {
                            session.IsLocked = true;
                            session.LockedAt = now;
                            session.LectureStatus = "Completed";
                            
                            // Ensure records exist even if we missed the window (e.g. service was down)
                            await EnsureAttendanceRecords(context, session);
                            
                            _logger.LogInformation($"Locked session {session.LectureSessionId}");
                        }
                    }
                }
                await context.SaveChangesAsync();
            }
        }

        private async Task EnsureAttendanceRecords(AppDbContext context, LectureSession session)
        {
             // Check if attendance records exist
             bool hasAttendance = await context.Attendances.AnyAsync(a => a.LectureSessionId == session.LectureSessionId);
             if (!hasAttendance)
             {
                 // Get all students in the section
                 var studentSections = await context.StudentSections
                     .Where(ss => ss.SectionId == session.SectionId)
                     .ToListAsync();

                 if (studentSections.Any())
                 {
                     var attendances = studentSections.Select(ss => new Attendance
                     {
                         StudentSectionId = ss.StudentSectionId,
                         LectureSessionId = session.LectureSessionId,
                         Status = "Present", // Default Present
                         IsLocked = false,
                         CreatedAt = DateTime.Now
                     }).ToList();

                     context.Attendances.AddRange(attendances);
                     // We need to save here to ensure records are created before we move on
                     // But the caller calls SaveChanges, so it's fine to just AddRange.
                 }
             }
        }
    }
}
