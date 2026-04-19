using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace api.Data
{
    public class ApplicationDBContext : IdentityDbContext<User>
    {
        public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options)
            : base(options)  // Sửa generic type
        {
        }

        public DbSet<CandidateProfile> CandidateProfiles { get; set; }
        public DbSet<Employer> Employers { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<CV> CVs { get; set; }
        public DbSet<JobApplication> JobApplications { get; set; }
        public DbSet<SavedJob> SavedJobs { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<JobReport> JobReports { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1:1 User - CandidateProfile (optional)
            modelBuilder.Entity<CandidateProfile>()
                .HasOne(cp => cp.User)
                .WithOne(u => u.CandidateProfile)
                .HasForeignKey<CandidateProfile>(cp => cp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // 1:1 User - Employer (optional)
            modelBuilder.Entity<Employer>()
                .HasOne(e => e.User)
                .WithOne(u => u.Employer)
                .HasForeignKey<Employer>(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Job - Employer (one-to-many)
            modelBuilder.Entity<Job>()
                .HasOne(j => j.Employer)
                .WithMany(e => e.Jobs)
                .HasForeignKey(j => j.EmployerId)
                .OnDelete(DeleteBehavior.Restrict);

            // CV - CandidateProfile (one-to-many)
            modelBuilder.Entity<CV>()
                .HasOne(c => c.CandidateProfile)
                .WithMany(p => p.CVs)
                .HasForeignKey(c => c.CandidateProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            // JobApplication - Job (one-to-many)
            modelBuilder.Entity<JobApplication>()
                .HasOne(ja => ja.Job)
                .WithMany(j => j.JobApplications)
                .HasForeignKey(ja => ja.JobId)
                .OnDelete(DeleteBehavior.Restrict);

            // JobApplication - CandidateProfile (one-to-many)
            modelBuilder.Entity<JobApplication>()
                .HasOne(ja => ja.CandidateProfile)
                .WithMany(cp => cp.JobApplications)
                .HasForeignKey(ja => ja.CandidateProfileId)
                .OnDelete(DeleteBehavior.Restrict);  // Dùng ClientCascade để tránh multiple cascade paths

            // JobApplication - CV (optional)
            modelBuilder.Entity<JobApplication>()
                .HasOne(ja => ja.CV)
                .WithMany(cv => cv.JobApplications)
                .HasForeignKey(ja => ja.CVId)
                .OnDelete(DeleteBehavior.SetNull);  // Nếu xóa CV thì set CVId = null

            // SavedJob - CandidateProfile (one-to-many)
            modelBuilder.Entity<SavedJob>()
                .HasOne(s => s.CandidateProfile)
                .WithMany(cp => cp.SavedJobs)
                .HasForeignKey(s => s.CandidateProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            // SavedJob - Job (one-to-many)
            modelBuilder.Entity<SavedJob>()
                .HasOne(s => s.Job)
                .WithMany(j => j.SavedJobs)
                .HasForeignKey(s => s.JobId)
                .OnDelete(DeleteBehavior.Cascade);

            // JobReport - Job (one-to-many)
            modelBuilder.Entity<JobReport>()
                .HasOne(r => r.Job)
                .WithMany(j => j.JobReports)
                .HasForeignKey(r => r.JobId)
                .OnDelete(DeleteBehavior.Cascade);

            // JobReport - User (one-to-many)
            modelBuilder.Entity<JobReport>()
                .HasOne(r => r.User)
                .WithMany(u => u.JobReports)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Thêm các index và constraint khác
            modelBuilder.Entity<CandidateProfile>()
                .HasIndex(cp => cp.UserId)
                .IsUnique();

            modelBuilder.Entity<Employer>()
                .HasIndex(e => e.UserId)
                .IsUnique();

            modelBuilder.Entity<Job>()
                .HasIndex(j => j.EmployerId);

            modelBuilder.Entity<JobApplication>()
                .HasIndex(ja => new { ja.JobId, ja.CandidateProfileId })
                .IsUnique();  // Mỗi candidate chỉ apply 1 lần cho 1 job

            modelBuilder.Entity<SavedJob>()
                .HasIndex(sj => new { sj.JobId, sj.CandidateProfileId })
                .IsUnique();  // Mỗi job chỉ được save 1 lần bởi 1 candidate
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Notification>()
                .HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
        }
    }
}
