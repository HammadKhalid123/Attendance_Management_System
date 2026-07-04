using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AttendanceManagementSystem.Models
{
    public class StudentSectionCreateViewModel
    {
        [Required(ErrorMessage = "Please select a section.")]
        public int SectionId { get; set; }

        [Required(ErrorMessage = "Please select at least one student.")]
        public List<int> SelectedStudentIds { get; set; } = new();

        public IEnumerable<SelectListItem>? Sections { get; set; }

        public IEnumerable<SelectListItem>? Students { get; set; }
    }
}
