using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AttendanceManagementSystem.Models;
using System.Data;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ExcelDataReader;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace AttendanceManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<User> _passwordHasher = new();

        public UserController(AppDbContext context)
        {
            _context = context;
        }

        // GET: User
        [HttpGet]
        public IActionResult GetStudentsBySection(int sectionId)
        {
            // Students in this section via StudentSection table
            var students = _context.StudentSections
                .Where(ss => ss.SectionId == sectionId)
                .Select(ss => ss.Student)
                .Where(u => u.RoleId == 3) // Only students
                .Distinct()
                .Select(u => new
                {
                    userId = u.UserId,
                    firstName = u.FirstName,
                    lastName = u.LastName
                })
                .ToList();

            return Json(students);
        }

        public async Task<IActionResult> Index()
        {
            // If user lands on /User directly (browser URL/back button), redirect into the Admin dashboard shell
            // so the sidebar remains visible.
            if (!IsDashboardRequest())
            {
                return RedirectToAction("Index", "Admin", new { @goto = Url.Action("Index", "User") });
            }

            var appDbContext = _context.Users.Include(u => u.Role);
            return View(await appDbContext.ToListAsync());
        }

        // GET: User/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(m => m.UserId == id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // GET: User/Create
        public IActionResult Create()
        {
            ViewData["RoleId"] = new SelectList(_context.Roles, "RoleId", "RoleName");
            return View(new UserCreateViewModel());
        }

        // POST: User/Create
        // For creating new users we use a dedicated view model so that
        // the plain-text password is never stored directly on the entity.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserCreateViewModel model)
        {
            // Normalize input
            model.FirstName = model.FirstName?.Trim() ?? string.Empty;
            model.LastName = model.LastName?.Trim() ?? string.Empty;
            model.Email = model.Email?.Trim() ?? string.Empty;
            model.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();

            if (string.IsNullOrWhiteSpace(model.FirstName))
            {
                ModelState.AddModelError(nameof(model.FirstName), "First name is required.");
            }

            if (string.IsNullOrWhiteSpace(model.LastName))
            {
                ModelState.AddModelError(nameof(model.LastName), "Last name is required.");
            }

            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "Email is required.");
            }

            if (!await _context.Roles.AnyAsync(r => r.RoleId == model.RoleId))
            {
                ModelState.AddModelError(nameof(model.RoleId), "Please select a valid role.");
            }

            if (!string.IsNullOrWhiteSpace(model.Email) &&
                await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "Email already exists.");
            }

            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(nameof(model.Password), "Password is required.");
            }

            if (ModelState.IsValid)
            {
                var user = new User
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    Phone = model.Phone,
                    RoleId = model.RoleId,
                    MustChangePassword = model.MustChangePassword,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                // Hash the plain-text password from the form
                user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

                try
                {
                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "User created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException)
                {
                    // Typically happens on DB constraint violations (duplicate email, required fields, etc.)
                    ModelState.AddModelError("", "Unable to create user. Please verify the details and try again.");
                }
            }

            ViewData["RoleId"] = new SelectList(_context.Roles, "RoleId", "RoleName", model.RoleId);
            return View(model);
        }

        // GET: User/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == id);
            if (user == null)
            {
                return NotFound();
            }

            var model = new UserEditViewModel
            {
                UserId = user.UserId,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Phone = user.Phone,
                RoleId = user.RoleId,
                IsActive = user.IsActive,
                MustChangePassword = user.MustChangePassword
            };

            ViewData["RoleId"] = new SelectList(_context.Roles, "RoleId", "RoleName", user.RoleId);
            return View(model);
        }

        // POST: User/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UserEditViewModel model)
        {
            if (id != model.UserId)
            {
                return NotFound();
            }

            // Normalize input
            model.FirstName = model.FirstName?.Trim() ?? string.Empty;
            model.LastName = model.LastName?.Trim() ?? string.Empty;
            model.Email = model.Email?.Trim() ?? string.Empty;
            model.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();

            if (string.IsNullOrWhiteSpace(model.FirstName))
            {
                ModelState.AddModelError(nameof(model.FirstName), "First name is required.");
            }

            if (string.IsNullOrWhiteSpace(model.LastName))
            {
                ModelState.AddModelError(nameof(model.LastName), "Last name is required.");
            }

            if (string.IsNullOrWhiteSpace(model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "Email is required.");
            }

            if (!await _context.Roles.AnyAsync(r => r.RoleId == model.RoleId))
            {
                ModelState.AddModelError(nameof(model.RoleId), "Please select a valid role.");
            }

            if (!string.IsNullOrWhiteSpace(model.Email) &&
                await _context.Users.AnyAsync(u => u.Email == model.Email && u.UserId != id))
            {
                ModelState.AddModelError(nameof(model.Email), "Email already exists.");
            }

            if (!string.IsNullOrWhiteSpace(model.NewPassword) && model.NewPassword.Length < 6)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "Password must be at least 6 characters.");
            }

            if (!ModelState.IsValid)
            {
                ViewData["RoleId"] = new SelectList(_context.Roles, "RoleId", "RoleName", model.RoleId);
                return View(model);
            }

            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
            if (existingUser == null)
            {
                return NotFound();
            }

            existingUser.FirstName = model.FirstName;
            existingUser.LastName = model.LastName;
            existingUser.Email = model.Email;
            existingUser.Phone = model.Phone;
            existingUser.RoleId = model.RoleId;
            existingUser.IsActive = model.IsActive;
            existingUser.MustChangePassword = model.MustChangePassword;

            if (!string.IsNullOrWhiteSpace(model.NewPassword))
            {
                // Hash the new password only when the admin opts to change it
                existingUser.PasswordHash = _passwordHasher.HashPassword(existingUser, model.NewPassword);
            }

            try
            {
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "User updated successfully.";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(existingUser.UserId))
                {
                    return NotFound();
                }
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: User/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(m => m.UserId == id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: User/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "User deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "User not found.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.UserId == id);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult ImportStudents()
        {
            if (TempData.TryGetValue("Imported", out var importedObj) && importedObj is string importedStr && int.TryParse(importedStr, out var imported))
            {
                ViewBag.Imported = imported;
            }

            if (TempData.TryGetValue("Errors", out var errorsObj) && errorsObj is string errorsJson && !string.IsNullOrWhiteSpace(errorsJson))
            {
                try
                {
                    ViewBag.Errors = System.Text.Json.JsonSerializer.Deserialize<List<string>>(errorsJson) ?? new List<string>();
                }
                catch
                {
                    ViewBag.Errors = new List<string> { "Unable to parse import errors." };
                }
            }

            int? selectedSectionId = null;
            if (TempData.TryGetValue("DefaultSectionId", out var defaultSectionObj) && defaultSectionObj is string defaultSectionStr && int.TryParse(defaultSectionStr, out var sid))
            {
                selectedSectionId = sid;
            }

            ViewData["Sections"] = new SelectList(_context.Sections.OrderBy(s => s.SectionName), "SectionId", "SectionName", selectedSectionId);
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportStudents(IFormFile file, int? sectionId)
        {
            if (file == null || file.Length == 0)
            {
                if (!IsDashboardRequest())
                {
                    TempData["ErrorMessage"] = "Please upload an Excel/CSV file.";
                    TempData["DefaultSectionId"] = sectionId?.ToString() ?? "";
                    return RedirectToAction(nameof(ImportStudents));
                }

                ModelState.AddModelError("", "Please upload an Excel/CSV file.");
                ViewData["Sections"] = new SelectList(_context.Sections.OrderBy(s => s.SectionName), "SectionId", "SectionName", sectionId);
                return View();
            }

            var (imported, errors) = await ImportUsersFromFile(file, "Student", sectionId, isStudent: true);

            ViewBag.Imported = imported;
            ViewBag.Errors = errors;
            ViewData["Sections"] = new SelectList(_context.Sections.OrderBy(s => s.SectionName), "SectionId", "SectionName", sectionId);

            if (!IsDashboardRequest())
            {
                TempData["Imported"] = imported.ToString();
                TempData["Errors"] = System.Text.Json.JsonSerializer.Serialize(errors ?? new List<string>());
                TempData["DefaultSectionId"] = sectionId?.ToString() ?? "";
                return RedirectToAction(nameof(ImportStudents));
            }

            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult ImportTeachers()
        {
            if (TempData.TryGetValue("Imported", out var importedObj) && importedObj is string importedStr && int.TryParse(importedStr, out var imported))
            {
                ViewBag.Imported = imported;
            }

            if (TempData.TryGetValue("Errors", out var errorsObj) && errorsObj is string errorsJson && !string.IsNullOrWhiteSpace(errorsJson))
            {
                try
                {
                    ViewBag.Errors = System.Text.Json.JsonSerializer.Deserialize<List<string>>(errorsJson) ?? new List<string>();
                }
                catch
                {
                    ViewBag.Errors = new List<string> { "Unable to parse import errors." };
                }
            }

            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportTeachers(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                if (!IsDashboardRequest())
                {
                    TempData["ErrorMessage"] = "Please upload an Excel/CSV file.";
                    return RedirectToAction(nameof(ImportTeachers));
                }

                ModelState.AddModelError("", "Please upload an Excel/CSV file.");
                return View();
            }

            var (imported, errors) = await ImportUsersFromFile(file, "Teacher", null, isStudent: false);

            ViewBag.Imported = imported;
            ViewBag.Errors = errors;

            if (!IsDashboardRequest())
            {
                TempData["Imported"] = imported.ToString();
                TempData["Errors"] = System.Text.Json.JsonSerializer.Serialize(errors ?? new List<string>());
                return RedirectToAction(nameof(ImportTeachers));
            }

            return View();
        }

        private bool IsDashboardRequest()
        {
            var requestedWith = Request.Headers["X-Requested-With"].ToString();
            return string.Equals(requestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                || string.Equals(requestedWith, "FetchNavigation", StringComparison.OrdinalIgnoreCase);
        }

        // -------------------------
        // Helper: import & parse
        // -------------------------
        private async Task<(int imported, List<string> errors)> ImportUsersFromFile(IFormFile file, string roleName, int? defaultSectionId, bool isStudent)
        {
            var errors = new List<string>();
            var imported = 0;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext != ".xlsx" && ext != ".xls" && ext != ".csv")
            {
                errors.Add("Unsupported file type. Please upload .xlsx, .xls or .csv file.");
                return (0, errors);
            }

            DataTable table = new DataTable();
            try
            {
                // required for ExcelDataReader
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                if (ext == ".csv")
                {
                    using var stream = file.OpenReadStream();
                    using var sr = new StreamReader(stream);
                    var headerLine = await sr.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(headerLine)) { errors.Add("CSV file has no header."); return (0, errors); }
                    var headers = SplitCsvLine(headerLine);
                    foreach (var h in headers) table.Columns.Add(h);
                    while (!sr.EndOfStream)
                    {
                        var line = await sr.ReadLineAsync();
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var values = SplitCsvLine(line);
                        var row = table.NewRow();
                        for (int i = 0; i < values.Length && i < headers.Length; i++) row[i] = values[i];
                        table.Rows.Add(row);
                    }
                }
                else
                {
                    using var stream = file.OpenReadStream();
                    using var reader = ExcelReaderFactory.CreateReader(stream);
                    var ds = reader.AsDataSet(new ExcelDataSetConfiguration { UseColumnDataType = false, ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true } });
                    if (ds.Tables.Count == 0) { errors.Add("No sheets found in Excel file."); return (0, errors); }
                    table = ds.Tables[0];
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Failed to read file: {ex.Message}");
                return (0, errors);
            }

            var colMap = table.Columns.Cast<DataColumn>().ToDictionary(c => c.ColumnName!.Trim().ToLower(), c => c.ColumnName!);
            if (!colMap.ContainsKey("email"))
            {
                errors.Add("Missing required column: Email");
                return (0, errors);
            }

            var role = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName);
            if (role == null) { errors.Add($"Role '{roleName}' not found."); return (0, errors); }

            var existingEmails = new HashSet<string>(_context.Users.Select(u => u.Email).ToList(), StringComparer.OrdinalIgnoreCase);
            var fileEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var usersToAdd = new List<User>();
            var studentSectionInfos = new List<(string Email, int SectionId)>();

            for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
            {
                var row = table.Rows[rowIndex];
                int displayRow = rowIndex + 2; // account for header row

                string GetCell(params string[] names)
                {
                    foreach (var n in names)
                    {
                        if (string.IsNullOrWhiteSpace(n)) continue;
                        if (colMap.TryGetValue(n.Trim().ToLower(), out var col))
                        {
                            return row[col]?.ToString()?.Trim() ?? "";
                        }
                    }
                    return "";
                }

                var email = GetCell("email");
                if (string.IsNullOrWhiteSpace(email)) { errors.Add($"Row {displayRow}: Email is required."); continue; }
                if (existingEmails.Contains(email)) { errors.Add($"Row {displayRow}: Email '{email}' already exists."); continue; }
                if (!fileEmails.Add(email)) { errors.Add($"Row {displayRow}: Duplicate email '{email}' in file."); continue; }

                var firstName = GetCell("firstname", "first name");
                var lastName = GetCell("lastname", "last name");
                var phone = GetCell("phone");
                var password = GetCell("password");
                if (string.IsNullOrWhiteSpace(password)) password = GenerateTempPassword();

                var user = new User
                {
                    FirstName = firstName ?? "",
                    LastName = lastName ?? "",
                    Email = email,
                    Phone = phone ?? "",
                    RoleId = role.RoleId,
                    IsActive = true,
                    MustChangePassword = true,
                    CreatedAt = DateTime.UtcNow
                };
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                usersToAdd.Add(user);

                if (isStudent)
                {
                    int? secId = null;
                    var secIdStr = GetCell("sectionid", "section id");
                    if (int.TryParse(secIdStr, out int parsed)) secId = parsed;
                    else
                    {
                        var sectionName = GetCell("sectionname", "section name");
                        if (!string.IsNullOrWhiteSpace(sectionName))
                        {
                            var section = await _context.Sections.FirstOrDefaultAsync(s => s.SectionName == sectionName);
                            if (section != null) secId = section.SectionId;
                        }
                    }
                    if (!secId.HasValue && defaultSectionId.HasValue) secId = defaultSectionId.Value;
                    if (secId.HasValue) studentSectionInfos.Add((email, secId.Value));
                }
            }

            if (usersToAdd.Any())
            {
                await _context.Users.AddRangeAsync(usersToAdd);
                await _context.SaveChangesAsync();
                imported = usersToAdd.Count;

                if (isStudent && studentSectionInfos.Any())
                {
                    foreach (var info in studentSectionInfos)
                    {
                        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == info.Email);
                        if (user == null) continue;
                        var exists = await _context.StudentSections.AnyAsync(ss => ss.StudentId == user.UserId && ss.SectionId == info.SectionId);
                        if (!exists)
                        {
                            _context.StudentSections.Add(new StudentSection { StudentId = user.UserId, SectionId = info.SectionId });
                        }
                    }
                    await _context.SaveChangesAsync();
                }
            }

            return (imported, errors);
        }

        private static string GenerateTempPassword(int length = 8)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
            var rnd = new Random();
            var sb = new StringBuilder();
            for (int i = 0; i < length; i++) sb.Append(chars[rnd.Next(chars.Length)]);
            return sb.ToString();
        }

        private static string[] SplitCsvLine(string line)
        {
            var pattern = ",(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)";
            var parts = Regex.Split(line ?? "", pattern);
            for (int i = 0; i < parts.Length; i++)
            {
                var s = parts[i].Trim();
                if (s.StartsWith("\"") && s.EndsWith("\"") && s.Length >= 2) s = s.Substring(1, s.Length - 2);
                parts[i] = s.Replace("\"\"", "\"");
            }
            return parts;
        }
    }
}
