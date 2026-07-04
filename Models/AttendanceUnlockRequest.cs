using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class AttendanceUnlockRequest
{
    public int UnlockRequestId { get; set; }

    public int LectureSessionId { get; set; }

    public int RequestedByTeacherId { get; set; }

    public DateTime RequestedAt { get; set; }

    public string? RequestReason { get; set; }

    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

    public int? ApprovedByAdminId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? AdminRemarks { get; set; }

    public virtual LectureSession LectureSession { get; set; } = null!;

    public virtual User RequestedByTeacher { get; set; } = null!;

    public virtual User? ApprovedByAdmin { get; set; }
}
