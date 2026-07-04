using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace AttendanceManagementSystem.Models;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Attendance> Attendances { get; set; }

    public virtual DbSet<AttendanceUnlockRequest> AttendanceUnlockRequests { get; set; }

    public virtual DbSet<Batch> Batches { get; set; }

    public virtual DbSet<Course> Courses { get; set; }

    public virtual DbSet<LectureSession> LectureSessions { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Section> Sections { get; set; }

    public virtual DbSet<StudentCourse> StudentCourses { get; set; }

    public virtual DbSet<StudentSection> StudentSections { get; set; }

    public virtual DbSet<TeacherCourse> TeacherCourses { get; set; }

    public virtual DbSet<TimeTable> TimeTables { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.HasKey(e => e.AttendanceId).HasName("PK__Attendan__8B69261C8EF08F82");

            entity.ToTable("Attendance");

            entity.HasIndex(e => new { e.StudentSectionId, e.LectureSessionId }, "UQ_Attendance").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.MarkedAt).HasColumnType("datetime");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Present");
            entity.Property(e => e.UnlockReason).HasMaxLength(255);

            entity.HasOne(d => d.LectureSession).WithMany(p => p.Attendances)
                .HasForeignKey(d => d.LectureSessionId)
                .HasConstraintName("FK_Attendance_LectureSession");

            entity.HasOne(d => d.MarkedByTeacher).WithMany(p => p.AttendanceMarkedByTeachers)
                .HasForeignKey(d => d.MarkedByTeacherId)
                .HasConstraintName("FK_Attendance_Teacher");

            entity.HasOne(d => d.StudentSection).WithMany(p => p.Attendances)
                .HasForeignKey(d => d.StudentSectionId)
                .HasConstraintName("FK_Attendance_StudentSection");

            entity.HasOne(d => d.UnlockedByAdmin).WithMany(p => p.AttendanceUnlockedByAdmins)
                .HasForeignKey(d => d.UnlockedByAdminId)
                .HasConstraintName("FK_Attendance_Admin");
        });

        modelBuilder.Entity<Batch>(entity =>
        {
            entity.HasKey(e => e.BatchId).HasName("PK__Batches__5D55CE5826DC40CA");

            entity.HasIndex(e => e.BatchName, "UQ__Batches__56AD32F5DF5655E5").IsUnique();

            entity.Property(e => e.BatchName).HasMaxLength(100);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(e => e.CourseId).HasName("PK__Courses__C92D71A7C735C460");

            entity.HasIndex(e => e.CourseCode, "UQ__Courses__FC00E000876E4C27").IsUnique();

            entity.Property(e => e.CourseCode).HasMaxLength(20);
            entity.Property(e => e.CourseName).HasMaxLength(255);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.CreditHours).HasDefaultValue(3);
            entity.Property(e => e.Description).HasMaxLength(255);
        });

        modelBuilder.Entity<LectureSession>(entity =>
        {
            entity.HasKey(e => e.LectureSessionId).HasName("PK__LectureS__A6A35FF3C04D80C9");

            entity.Property(e => e.AttendanceEndWindow)
                .HasComputedColumnSql("(dateadd(minute,(1)+[AttendanceWindowMinutes],[ScheduledStart]))", false)
                .HasColumnType("datetime");
            entity.Property(e => e.AttendanceStartWindow)
                .HasComputedColumnSql("(dateadd(minute,(1),[ScheduledStart]))", false)
                .HasColumnType("datetime");
            entity.Property(e => e.AttendanceWindowMinutes).HasDefaultValue(10);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.LectureStatus)
                .HasMaxLength(20)
                .HasDefaultValue("Scheduled");
            entity.Property(e => e.LockedAt).HasColumnType("datetime");
            entity.Property(e => e.ScheduledEnd).HasColumnType("datetime");
            entity.Property(e => e.ScheduledStart).HasColumnType("datetime");

            entity.HasOne(d => d.Course).WithMany(p => p.LectureSessions)
                .HasForeignKey(d => d.CourseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LectureSessions_Course");

            entity.HasOne(d => d.Section).WithMany(p => p.LectureSessions)
                .HasForeignKey(d => d.SectionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LectureSessions_Section");

            entity.HasOne(d => d.Teacher).WithMany(p => p.LectureSessions)
                .HasForeignKey(d => d.TeacherId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LectureSessions_Teacher");

            entity.HasOne(d => d.TimeTable).WithMany(p => p.LectureSessions)
                .HasForeignKey(d => d.TimeTableId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LectureSessions_TimeTable");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__Roles__8AFACE1AFBB40C3C");

            entity.HasIndex(e => e.RoleName, "UQ__Roles__8A2B6160FF234181").IsUnique();

            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<Section>(entity =>
        {
            entity.HasKey(e => e.SectionId).HasName("PK__Sections__80EF0872B5ACF9F8");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.SectionName).HasMaxLength(10);

            entity.HasOne(d => d.Batch).WithMany(p => p.Sections)
                .HasForeignKey(d => d.BatchId)
                .HasConstraintName("FK_Sections_Batches");
        });

        modelBuilder.Entity<StudentCourse>(entity =>
{
    entity.HasKey(e => e.StudentCourseId)
          .HasName("PK__StudentC__7E3E2F929CEC2D1B");

    entity.HasIndex(e => new { e.StudentId, e.CourseId, e.SectionId }, "UQ_StudentCourse")
          .IsUnique();

    entity.Property(e => e.EnrolledAt)
          .HasDefaultValueSql("(getdate())")
          .HasColumnType("datetime");

    entity.Property(e => e.Status)
          .HasMaxLength(20)
          .HasDefaultValue("active");

    entity.HasOne(d => d.Course)
          .WithMany(p => p.StudentCourses)
          .HasForeignKey(d => d.CourseId)
          .HasConstraintName("FK_StudentCourses_Course");

    entity.HasOne(d => d.Section)
          .WithMany(p => p.StudentCourses)
          .HasForeignKey(d => d.SectionId)
          .HasConstraintName("FK_StudentCourses_Section");

    entity.HasOne(d => d.Student)
          .WithMany(p => p.StudentCourses)
          .HasForeignKey(d => d.StudentId)
          .HasConstraintName("FK_StudentCourses_Student");

    // NEW: Configure the Batch relationship
    entity.HasOne(d => d.Batch)
          .WithMany()  // Or use Batch.Sections if Batch has a collection for StudentCourse
          .HasForeignKey(d => d.BatchId)
          .HasConstraintName("FK_StudentCourses_Batch");
});

        modelBuilder.Entity<StudentSection>(entity =>
        {
            entity.HasKey(e => e.StudentSectionId).HasName("PK__StudentS__D9D803B9F5D330F8");

            entity.HasIndex(e => new { e.StudentId, e.SectionId }, "UQ_StudentSection").IsUnique();

            entity.Property(e => e.EnrolledAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Section).WithMany(p => p.StudentSections)
                .HasForeignKey(d => d.SectionId)
                .HasConstraintName("FK_StudentSections_Section");

            entity.HasOne(d => d.Student).WithMany(p => p.StudentSections)
                .HasForeignKey(d => d.StudentId)
                .HasConstraintName("FK_StudentSections_Student");
        });

        modelBuilder.Entity<TeacherCourse>(entity =>
        {
            entity.HasKey(e => e.TeacherCourseId).HasName("PK__TeacherC__73CDCFBBE98F7476");

            entity.HasIndex(e => new { e.TeacherId, e.CourseId, e.SectionId }, "UQ_TeacherCourse").IsUnique();

            entity.Property(e => e.AssignedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Course).WithMany(p => p.TeacherCourses)
                .HasForeignKey(d => d.CourseId)
                .HasConstraintName("FK_TeacherCourses_Course");

            entity.HasOne(d => d.Section).WithMany(p => p.TeacherCourses)
                .HasForeignKey(d => d.SectionId)
                .HasConstraintName("FK_TeacherCourses_Section");

            entity.HasOne(d => d.Teacher).WithMany(p => p.TeacherCourses)
                .HasForeignKey(d => d.TeacherId)
                .HasConstraintName("FK_TeacherCourses_Teacher");
        });

        modelBuilder.Entity<TimeTable>(entity =>
        {
            entity.HasKey(e => e.TimeTableId).HasName("PK__TimeTabl__C087BD0AEBA42E98");

            entity.ToTable("TimeTable");

            entity.HasIndex(e => new { e.CourseId, e.SectionId, e.DayOfWeek, e.StartTime }, "UQ_TimeTable").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.DayOfWeek).HasMaxLength(10);
            entity.Property(e => e.Room).HasMaxLength(50);

            entity.HasOne(d => d.Course).WithMany(p => p.TimeTables)
                .HasForeignKey(d => d.CourseId)
                .HasConstraintName("FK_TimeTable_Course");

            entity.HasOne(d => d.Section).WithMany(p => p.TimeTables)
                .HasForeignKey(d => d.SectionId)
                .HasConstraintName("FK_TimeTable_Section");

            entity.HasOne(d => d.Teacher).WithMany(p => p.TimeTables)
                .HasForeignKey(d => d.TeacherId)
                .HasConstraintName("FK_TimeTable_Teacher");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4C65838188");

            entity.HasIndex(e => e.Email, "UQ__Users__A9D105344F2F5835").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FirstName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LastName).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(25);

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Users__RoleId__589C25F3");
        });

        modelBuilder.Entity<AttendanceUnlockRequest>(entity =>
        {
            entity.HasKey(e => e.UnlockRequestId);

            entity.Property(e => e.RequestedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ApprovedAt).HasColumnType("datetime");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Pending");
            entity.Property(e => e.RequestReason).HasMaxLength(500);
            entity.Property(e => e.AdminRemarks).HasMaxLength(500);

            entity.HasOne(d => d.LectureSession).WithMany(p => p.UnlockRequests)
                .HasForeignKey(d => d.LectureSessionId)
                .HasConstraintName("FK_UnlockRequest_LectureSession");

            entity.HasOne(d => d.RequestedByTeacher).WithMany(p => p.UnlockRequestsCreated)
                .HasForeignKey(d => d.RequestedByTeacherId)
                .HasConstraintName("FK_UnlockRequest_Teacher");

            entity.HasOne(d => d.ApprovedByAdmin).WithMany(p => p.UnlockRequestsApproved)
                .HasForeignKey(d => d.ApprovedByAdminId)
                .HasConstraintName("FK_UnlockRequest_Admin");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
