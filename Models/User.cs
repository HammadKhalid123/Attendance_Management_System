using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class User
{
    public int UserId { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string FullName => $"{FirstName} {LastName}";

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = null!;

    public int RoleId { get; set; }

    public bool IsActive { get; set; }

    public bool MustChangePassword { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Attendance> AttendanceMarkedByTeachers { get; set; } = new List<Attendance>();

    public virtual ICollection<Attendance> AttendanceUnlockedByAdmins { get; set; } = new List<Attendance>();

    public virtual ICollection<AttendanceUnlockRequest> UnlockRequestsCreated { get; set; } = new List<AttendanceUnlockRequest>();

    public virtual ICollection<AttendanceUnlockRequest> UnlockRequestsApproved { get; set; } = new List<AttendanceUnlockRequest>();

    public virtual ICollection<LectureSession> LectureSessions { get; set; } = new List<LectureSession>();

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<StudentCourse> StudentCourses { get; set; } = new List<StudentCourse>();

    public virtual ICollection<StudentSection> StudentSections { get; set; } = new List<StudentSection>();

    public virtual ICollection<TeacherCourse> TeacherCourses { get; set; } = new List<TeacherCourse>();

    public virtual ICollection<TimeTable> TimeTables { get; set; } = new List<TimeTable>();
}
