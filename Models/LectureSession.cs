using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class LectureSession
{
    public int LectureSessionId { get; set; }

    public int TimeTableId { get; set; }

    public int SectionId { get; set; }

    public int CourseId { get; set; }

    public int TeacherId { get; set; }

    public DateOnly LectureDate { get; set; }

    public DateTime ScheduledStart { get; set; }

    public DateTime ScheduledEnd { get; set; }

    public int AttendanceWindowMinutes { get; set; }

    public DateTime? AttendanceStartWindow { get; set; }

    public DateTime? AttendanceEndWindow { get; set; }

    public string LectureStatus { get; set; } = null!;

    public bool IsLocked { get; set; }

    public int? LockedBy { get; set; }

    public DateTime? LockedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();

    public virtual ICollection<AttendanceUnlockRequest> UnlockRequests { get; set; } = new List<AttendanceUnlockRequest>();

    public virtual Course Course { get; set; } = null!;

    public virtual Section Section { get; set; } = null!;

    public virtual User Teacher { get; set; } = null!;

    public virtual TimeTable TimeTable { get; set; } = null!;
}
