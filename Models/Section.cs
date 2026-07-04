using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AttendanceManagementSystem.Models;

public partial class Section
{
    public int SectionId { get; set; }

    [Required]
    [StringLength(10, ErrorMessage = "Section name 10 characters se zyada nahi ho sakta.")]
    public string SectionName { get; set; } = null!;

    [Required]
    public int BatchId { get; set; }

    public DateTime CreatedAt { get; set; }

    [ValidateNever]
    public virtual Batch Batch { get; set; } = null!;

    [ValidateNever]
    public virtual ICollection<LectureSession> LectureSessions { get; set; } = new List<LectureSession>();

    [ValidateNever]
    public virtual ICollection<StudentCourse> StudentCourses { get; set; } = new List<StudentCourse>();

    [ValidateNever]
    public virtual ICollection<StudentSection> StudentSections { get; set; } = new List<StudentSection>();

    [ValidateNever]
    public virtual ICollection<TeacherCourse> TeacherCourses { get; set; } = new List<TeacherCourse>();

    [ValidateNever]
    public virtual ICollection<TimeTable> TimeTables { get; set; } = new List<TimeTable>();
}
