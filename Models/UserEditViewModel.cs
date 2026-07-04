using System.ComponentModel.DataAnnotations;

namespace AttendanceManagementSystem.Models;

public class UserEditViewModel
{
    public int UserId { get; set; }

    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [StringLength(25)]
    public string? Phone { get; set; }

    public int RoleId { get; set; }

    public bool IsActive { get; set; }

    public bool MustChangePassword { get; set; }

    [StringLength(255)]
    [DataType(DataType.Password)]
    public string? NewPassword { get; set; }
}