using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AttendanceManagementSystem.Models
{
    public class TeacherCourseViewModel
    {
        public int TeacherId { get; set; }
        public int CourseId { get; set; }
        public int BatchId { get; set; }
        public List<int> SectionIds { get; set; } = new List<int>();

        // For populating dropdowns and checkboxes
        public IEnumerable<User>? Teachers { get; set; }
        public IEnumerable<Course>? Courses { get; set; }
        public IEnumerable<Batch>? Batches { get; set; }
        public IEnumerable<Section>? Sections { get; set; }
    }

}
