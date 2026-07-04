using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class Attendance
{
    public int AttendanceId { get; set; }

    public int StudentSectionId { get; set; }

    public int LectureSessionId { get; set; }

    public string Status { get; set; } = null!;

    public int? MarkedByTeacherId { get; set; }

    public DateTime? MarkedAt { get; set; }

    public bool IsLocked { get; set; }

    public int? UnlockedByAdminId { get; set; }

    public string? UnlockReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual LectureSession LectureSession { get; set; } = null!;

    public virtual User? MarkedByTeacher { get; set; }

    public virtual StudentSection StudentSection { get; set; } = null!;

    public virtual User? UnlockedByAdmin { get; set; }
}
