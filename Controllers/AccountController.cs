using System;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using AttendanceManagementSystem.Models;
using AttendanceManagementSystem.Services;
using Microsoft.Extensions.Logging;

namespace AttendanceManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IJwtService _jwtService;
        private readonly PasswordHasher<User> _passwordHasher = new();
        private readonly ILogger<AccountController> _logger;
        private readonly IWebHostEnvironment _env;

        public AccountController(
            AppDbContext context,
            IEmailService emailService,
            IJwtService jwtService,
            ILogger<AccountController> logger,
            IWebHostEnvironment env)
        {
            _context = context;
            _emailService = emailService;
            _jwtService = jwtService;
            _logger = logger;
            _env = env;
        }

        // ============================
        // LOGIN
        // ============================
        [HttpGet]
        public IActionResult Login()
        {
            if (Request.Query.TryGetValue("expired", out var expiredFlag) && expiredFlag == "1")
            {
                ViewBag.Error = "Session expired. Please login again.";
            }

            var token = Request.Cookies["jwt"];
            if (!string.IsNullOrEmpty(token))
            {
                var principal = _jwtService.ValidateToken(token);
                if (principal != null)
                {
                    var role = principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
                    return role switch
                    {
                        "Admin" => RedirectToAction("Index", "Admin"),
                        // Redirect teachers/students to their Index actions (no Dashboard action exists)
                        "Teacher" => RedirectToAction("Index", "Teacher"),
                        "Student" => RedirectToAction("Index", "Student"),
                        _ => View()
                    };
                }
                Response.Cookies.Delete("jwt");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Email and Password are required.";
                return View();
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == email && u.IsActive);

            if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            PasswordVerificationResult verifyResult;
            try
            {
                verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                _logger.LogWarning(ex, "Invalid password hash for user {Email}", email);
                ViewBag.Error = "Password data is invalid. Please reset your password.";
                return View();
            }

            if (verifyResult == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            if (user.MustChangePassword)
            {
                var tempToken = _jwtService.GenerateToken(user);
                Response.Cookies.Append("jwt", tempToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTime.UtcNow.AddMinutes(30)
                });
                return RedirectToAction("ChangePassword");
            }

            var token = _jwtService.GenerateToken(user);

            Response.Cookies.Append("jwt", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddMinutes(30)
            });

            return user.Role.RoleName switch
            {
                "Admin" => RedirectToAction("Index", "Admin"),
                "Teacher" => RedirectToAction("Index", "Teacher"),
                "Student" => RedirectToAction("Index", "Student"),
                _ => RedirectToAction("Login")
            };
        }

        // ============================
        // TEST EMAIL (FOR DEBUGGING)
        // ============================
        [HttpGet]
        public async Task<IActionResult> TestEmail()
        {
            try
            {
                await _emailService.SendEmailAsync(
                    "hmmughal754@gmail.com",
                    "Test Email",
                    "<h3>Test</h3><p>If you receive this, email is working!</p>"
                );
                _logger.LogInformation("Test email sent successfully.");
                return Content("Email sent successfully! Check your inbox.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Test email failed.");
                if (_env.IsDevelopment())
                    return Content($"Email failed (dev details): {ex}"); // full exception in dev
                return Content($"Email failed: {ex.Message}");
            }
        }

        // ============================
        // SEED STUDENT PASSWORD (FOR TESTING)
        // ============================
        [HttpGet]
        public async Task<IActionResult> SeedStudentPassword()
        {
            var student = await _context.Users.FirstOrDefaultAsync(u => u.Email == "ali.student@example.com");
            if (student == null)
                return Content("Student not found.");

            student.PasswordHash = _passwordHasher.HashPassword(student, "student123");
            await _context.SaveChangesAsync();

            return Content("Student password hashed and updated successfully.");
        }

        // ============================
        // LOGOUT
        // ============================
        public IActionResult Logout()
        {
            Response.Cookies.Delete("jwt");
            return RedirectToAction("Login");
        }

        // ============================
        // CHANGE PASSWORD (JWT BASED)
        // ============================
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword() => View();

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string currentPassword,
            string newPassword,
            string confirmPassword)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null)
                return RedirectToAction("Login");

            int userId = int.Parse(userIdClaim);

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return RedirectToAction("Login");

            if (_passwordHasher.VerifyHashedPassword(
                    user, user.PasswordHash, currentPassword)
                == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Current password is incorrect.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                ViewBag.Error = "Password must be at least 6 characters.";
                return View();
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
            user.MustChangePassword = false;

            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Password changed successfully. Please login again.";

            Response.Cookies.Delete("jwt");

            // Always redirect to Login after password change since JWT is deleted
            return RedirectToAction("Login");
        }

        // ============================
        // FORGOT PASSWORD (OTP) - Using TempData
        // ============================
        [HttpGet]
        public IActionResult ForgotPassword() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Email is required.";
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.IsActive);

            if (user == null)
            {
                ViewBag.SuccessMessage = "If the email exists, an OTP has been sent.";
                return View();
            }

            string otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

            TempData["ResetOTP"] = otp;
            TempData["ResetEmail"] = email;
            TempData["ResetOTPExpiry"] = DateTime.UtcNow.AddMinutes(10).ToString("O");

            HttpContext.Session.SetString("ResetOTP", otp);
            HttpContext.Session.SetString("ResetEmail", email);
            HttpContext.Session.SetString("ResetOTPExpiry", DateTime.UtcNow.AddMinutes(10).ToString("O"));

            if (_env.IsDevelopment())
            {
                _logger.LogInformation("Generated OTP {Otp} for {Email}", otp, email);
            }

            string body = $@"
                <h3>Password Reset OTP</h3>
                <p>Your OTP is <b>{otp}</b></p>
                <p>This OTP will expire in 10 minutes.</p>
                <p>If you didn't request this, please ignore this email.</p>";

            try
            {
                _logger.LogInformation("Sending OTP email to {Email}", email);
                await _emailService.SendEmailAsync(email, "Password Reset OTP", body);
                _logger.LogInformation("OTP email sent to {Email}", email);

                TempData["SuccessMessage"] = "OTP sent to your email. Please check your inbox.";
                return RedirectToAction("VerifyOTP");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send OTP email to {Email}", email);

                var userMessage = "Failed to send OTP email. Please check SMTP/email settings (Gmail often requires 2FA + app password).";
                if (_env.IsDevelopment())
                {
                    userMessage += $" Debug: {ex.GetType().Name}: {ex.Message}";
                    ViewBag.DebugException = ex.ToString();
                    ViewBag.DebugOTP = otp;
                }

                ViewBag.Error = userMessage;

                // Keep the generated OTP so the flow can continue for testing without SMTP
                TempData["ResetEmail"] = email;
                TempData["ResetOTP"] = otp;
                TempData["ResetOTPExpiry"] = DateTime.UtcNow.AddMinutes(10).ToString("O");
                HttpContext.Session.SetString("ResetEmail", email);
                HttpContext.Session.SetString("ResetOTP", otp);
                HttpContext.Session.SetString("ResetOTPExpiry", DateTime.UtcNow.AddMinutes(10).ToString("O"));

                return View();
            }
        }

        // ============================
        // VERIFY OTP
        // ============================
        [HttpGet]
        public IActionResult VerifyOTP()
        {
            var emailSession = HttpContext.Session.GetString("ResetEmail");
            var otpSession = HttpContext.Session.GetString("ResetOTP");
            var expirySession = HttpContext.Session.GetString("ResetOTPExpiry");

            if (emailSession == null && TempData.Peek("ResetEmail") == null)
                return RedirectToAction("ForgotPassword");

            if (TempData.ContainsKey("SuccessMessage"))
            {
                ViewBag.SuccessMessage = TempData["SuccessMessage"];
                TempData.Remove("SuccessMessage");
            }

            if (emailSession != null)
            {
                TempData["ResetEmail"] = emailSession;
                TempData["ResetOTP"] = otpSession;
                TempData["ResetOTPExpiry"] = expirySession;
                TempData.Keep("ResetEmail");
                TempData.Keep("ResetOTP");
                TempData.Keep("ResetOTPExpiry");
            }
            else
            {
                TempData.Keep("ResetEmail");
                TempData.Keep("ResetOTP");
                TempData.Keep("ResetOTPExpiry");
            }

            if (_env.IsDevelopment() && (ViewBag.DebugOTP == null) && TempData["ResetOTP"] != null)
            {
                ViewBag.DebugOTP = TempData["ResetOTP"];
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOTP(string otp)
        {
            var sessionOtp = HttpContext.Session.GetString("ResetOTP") ?? TempData.Peek("ResetOTP")?.ToString();
            var expiryStr = HttpContext.Session.GetString("ResetOTPExpiry") ?? TempData.Peek("ResetOTPExpiry")?.ToString();

            if (sessionOtp == null || expiryStr == null)
            {
                ViewBag.Error = "OTP session expired.";
                return View();
            }

            if (DateTime.UtcNow > DateTime.Parse(expiryStr))
            {
                ViewBag.Error = "OTP expired.";
                TempData.Keep("ResetEmail");
                TempData.Keep("ResetOTP");
                TempData.Keep("ResetOTPExpiry");
                return View();
            }

            if (otp != sessionOtp)
            {
                ViewBag.Error = "Invalid OTP.";
                TempData.Keep("ResetEmail");
                TempData.Keep("ResetOTP");
                TempData.Keep("ResetOTPExpiry");
                return View();
            }

            HttpContext.Session.Remove("ResetOTP");
            TempData.Remove("ResetOTP");
            TempData.Keep("ResetEmail");

            return RedirectToAction("ResetPassword");
        }

        // ============================
        // RESET PASSWORD
        // ============================
        [HttpGet]
        public IActionResult ResetPassword()
        {
            var email = HttpContext.Session.GetString("ResetEmail") ?? TempData.Peek("ResetEmail")?.ToString();
            if (email == null)
                return RedirectToAction("ForgotPassword");

            TempData["ResetEmail"] = email;
            TempData.Keep("ResetEmail");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string newPassword,
            string confirmPassword)
        {
            var email = TempData["ResetEmail"]?.ToString() ?? HttpContext.Session.GetString("ResetEmail");
            if (email == null)
                return RedirectToAction("ForgotPassword");

            if (newPassword != confirmPassword || newPassword.Length < 6)
            {
                ViewBag.Error = "Invalid password.";
                TempData.Keep("ResetEmail");
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                return RedirectToAction("Login");

            user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
            user.MustChangePassword = false;

            _context.Update(user);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("ResetEmail");
            HttpContext.Session.Remove("ResetOTP");
            HttpContext.Session.Remove("ResetOTPExpiry");
            TempData.Remove("ResetEmail");
            TempData.Remove("ResetOTP");
            TempData.Remove("ResetOTPExpiry");

            TempData["SuccessMessage"] = "Password reset successful.";
            return RedirectToAction("Login");
        }
    }
}