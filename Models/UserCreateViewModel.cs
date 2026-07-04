using System;

namespace AttendanceManagementSystem.Models
{
    // View model used only for the User/Create form
    public class UserCreateViewModel
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? Phone { get; set; }

        // Plain-text password coming from the form; will be hashed
        public string Password { get; set; } = string.Empty;

        public int RoleId { get; set; }

        public bool MustChangePassword { get; set; }
    }
}
