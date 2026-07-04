using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class TeacherCourse
{
    public int TeacherCourseId { get; set; }

    public int TeacherId { get; set; }

    public int CourseId { get; set; }

    public int SectionId { get; set; }

    public DateTime AssignedAt { get; set; }

    public virtual Course Course { get; set; } = null!;

    public virtual Section Section { get; set; } = null!;

    public virtual User Teacher { get; set; } = null!;
}
