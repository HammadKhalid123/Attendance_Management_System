using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AttendanceManagementSystem.Models;

public partial class StudentCourse
{
    public int StudentCourseId { get; set; }

    [Required]
    public int StudentId { get; set; }

    [Required]
    public int CourseId { get; set; }

    [Required]
    public int SectionId { get; set; }

    [Required]
    public string Status { get; set; } = null!;

    public DateTime EnrolledAt { get; set; }
    
    [NotMapped]
    public int BatchId { get; set; }

    public virtual Course Course { get; set; } = null!;

    public virtual Section Section { get; set; } = null!;

    public virtual User Student { get; set; } = null!;
    
    [NotMapped]
    public virtual Batch? Batch { get; set; }
}
