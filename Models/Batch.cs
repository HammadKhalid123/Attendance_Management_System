using System;
using System.Collections.Generic;

namespace AttendanceManagementSystem.Models;

public partial class Batch
{
    public int BatchId { get; set; }

    public string BatchName { get; set; } = null!;

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Section> Sections { get; set; } = new List<Section>();
}
