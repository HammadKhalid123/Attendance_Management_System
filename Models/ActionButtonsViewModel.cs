using System;

namespace AttendanceManagementSystem.Models
{
    public class ActionButtonsViewModel
    {
        public int Id { get; set; }

        public string? DetailsAriaLabel { get; set; }

        public string? EditAriaLabel { get; set; }

        public string? DeleteAriaLabel { get; set; }

        /// <summary>
        /// Optional flag to hide the Edit button (e.g., read-only entities).
        /// </summary>
        public bool ShowEdit { get; set; } = true;

        /// <summary>
        /// Optional flag to hide the Delete button (e.g., protected records).
        /// </summary>
        public bool ShowDelete { get; set; } = true;
    }
}
