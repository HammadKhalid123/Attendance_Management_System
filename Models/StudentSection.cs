using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class StudentSection
{
    public int StudentSectionId { get; set; }

    public int StudentId { get; set; }

    public int SectionId { get; set; }

    public DateTime EnrolledAt { get; set; }

    public virtual ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();

    public virtual Section Section { get; set; } = null!;

    public virtual User Student { get; set; } = null!;
}
