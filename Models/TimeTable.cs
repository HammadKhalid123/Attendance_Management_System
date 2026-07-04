using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class TimeTable
{
    public int TimeTableId { get; set; }

    public int CourseId { get; set; }

    public int SectionId { get; set; }

    public int TeacherId { get; set; }

    public string DayOfWeek { get; set; } = null!;

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public string? Room { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Course Course { get; set; } = null!;

    public virtual ICollection<LectureSession> LectureSessions { get; set; } = new List<LectureSession>();

    public virtual Section Section { get; set; } = null!;

    public virtual User Teacher { get; set; } = null!;
}
