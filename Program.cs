using AttendanceManagementSystem.Models;
using AttendanceManagementSystem.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Enable console logging for development troubleshooting
builder.Logging.AddConsole();

// ==============================
// 1️⃣ MVC
// ==============================
builder.Services.AddControllersWithViews();

// ==============================
// 2️⃣ Database
// ==============================
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

// ==============================
// 3️⃣ Application Services
// ==============================
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<JwtMiddleware>();

// Background Service for Lecture Generation & Status Updates
builder.Services.AddHostedService<LectureBackgroundService>();

builder.Services.AddHttpContextAccessor();

// Make sure session store is available for session + session-backed TempData
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<ITempDataProvider, SessionStateTempDataProvider>();

// ==============================
// 4️⃣ TempData (for OTP only)
// ==============================
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10); // Short for OTP only
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ==============================
// 5️⃣ JWT Authentication
// ==============================
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured."))
            ),

            ClockSkew = TimeSpan.Zero
        };
    });

// ==============================
// 6️⃣ Build App
// ==============================
var app = builder.Build();

// ==============================
// 7️⃣ Ensure Database is Created
// ==============================
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ==============================
// 8️⃣ Error Handling
// ==============================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ==============================
// 9️⃣ Middleware Pipeline
// ==============================
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession(); // ✅ Keep for TempData support

app.UseAuthentication();
app.UseMiddleware<JwtMiddleware>(); // ✅ Attach JWT user to context
app.UseAuthorization();

// ==============================
// 🔟 Routing
// ==============================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();
