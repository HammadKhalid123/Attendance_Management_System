using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public class SessionAttendanceSummary
{
    public int LectureSessionId { get; set; }
    public DateOnly LectureDate { get; set; }
    public DateTime ScheduledStart { get; set; }
    public DateTime ScheduledEnd { get; set; }
    public string CourseName { get; set; } = null!;
    public string SectionName { get; set; } = null!;
    public string TeacherName { get; set; } = null!;
    public int TotalStudents { get; set; }
    public int TotalPresent { get; set; }
    public int TotalAbsent { get; set; }
    public int TotalLeave { get; set; }
    public bool IsLocked { get; set; }
    public int? LockedBy { get; set; }
    public DateTime? LockedAt { get; set; }
    public List<SessionAttendanceDetail> AttendanceDetails { get; set; } = new();
}

public class SessionAttendanceDetail
{
    public int AttendanceId { get; set; }
    public string StudentName { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string? MarkedByTeacherName { get; set; }
    public DateTime? MarkedAt { get; set; }
    public bool IsLocked { get; set; }
}
