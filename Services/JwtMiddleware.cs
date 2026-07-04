using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using AttendanceManagementSystem.Models;

namespace AttendanceManagementSystem.Services
{
    public class JwtMiddleware : IMiddleware
    {
        private readonly AppDbContext _context;
        private readonly IJwtService _jwtService;

        public JwtMiddleware(AppDbContext context, IJwtService jwtService)
        {
            _context = context;
            _jwtService = jwtService;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            string? token = null;

            // 1️⃣ Read JWT from Cookie
            if (context.Request.Cookies.ContainsKey("jwt"))
            {
                token = context.Request.Cookies["jwt"];
            }

            // 2️⃣ Fallback: Read JWT from Authorization Header
            if (string.IsNullOrWhiteSpace(token))
            {
                var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(authHeader) &&
                    authHeader.StartsWith("Bearer "))
                {
                    token = authHeader.Split(' ').Last();
                }
            }

            // 3️⃣ Validate token & attach user
            if (!string.IsNullOrWhiteSpace(token))
            {
                try
                {
                    var principal = _jwtService.ValidateToken(token);

                    if (principal != null)
                    {
                        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);

                        if (userIdClaim != null &&
                            int.TryParse(userIdClaim.Value, out int userId))
                        {
                            var user = await _context.Users
                                .Include(u => u.Role)
                                .FirstOrDefaultAsync(u => u.UserId == userId);

                            if (user != null)
                            {
                                context.Items["User"] = user;
                                context.User = principal; // ✅ Set authentication

                                // Sliding refresh: extend token close to expiry so active users are not kicked out suddenly
                                RefreshTokenIfNeeded(context, user, token);

                                // Sync session with JWT so UI has role/name on hard refresh with existing cookie
                                if (context.Session.GetString("Role") == null)
                                {
                                    var displayName = $"{user.FirstName} {user.LastName}".Trim();
                                    context.Session.SetString("Role", user.Role?.RoleName ?? string.Empty);
                                    context.Session.SetString("UserName", displayName);
                                    context.Session.SetInt32("UserId", user.UserId);
                                }
                            }
                        }
                    }
                }
                catch (SecurityTokenExpiredException)
                {
                    // Token expired: remove cookie and redirect to login with a friendly message
                    context.Response.Cookies.Delete("jwt");

                    var path = context.Request.Path.HasValue ? context.Request.Path.Value : string.Empty;
                    if (!string.Equals(path, "/Account/Login", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.Redirect("/Account/Login?expired=1");
                        return;
                    }
                }
                catch
                {
                    // ❌ Invalid token → clear cookie so we don't keep failing
                    context.Response.Cookies.Delete("jwt");
                }
            }

            await next(context);
        }

        private void RefreshTokenIfNeeded(HttpContext context, User user, string currentToken)
        {
            var handler = new JwtSecurityTokenHandler();
            JwtSecurityToken? jwtToken;

            try
            {
                jwtToken = handler.ReadJwtToken(currentToken);
            }
            catch
            {
                return;
            }

            var timeToExpire = jwtToken.ValidTo - DateTime.UtcNow;

            // Refresh if less than 5 minutes remain
            if (timeToExpire > TimeSpan.Zero && timeToExpire <= TimeSpan.FromMinutes(5))
            {
                var newToken = _jwtService.GenerateToken(user);
                var parsedNewToken = handler.ReadJwtToken(newToken);

                context.Response.Cookies.Append("jwt", newToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Strict,
                    Expires = parsedNewToken.ValidTo
                });
            }
        }
    }
}
