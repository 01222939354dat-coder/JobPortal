using JobPortal.Models.Entities;
using JobPortal.Models.Enums;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobApplication> Applications => Set<JobApplication>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // bắt buộc gọi để Identity tạo bảng AspNet*

        // ---- Company (R1: 1 – 0..1, UQ UserId, Restrict) ----
        b.Entity<Company>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User)
             .WithOne(u => u.Company)
             .HasForeignKey<Company>(x => x.UserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Category / Location: tên duy nhất ----
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Location>().HasIndex(x => x.Name).IsUnique();

        // ---- Job (R2, R3, R4: Restrict) ----
        b.Entity<Job>(e =>
        {
            e.HasOne(x => x.Company).WithMany(c => c.Jobs)
             .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Category).WithMany(c => c.Jobs)
             .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Location).WithMany(l => l.Jobs)
             .HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.SalaryMin).HasColumnType("decimal(18,0)");
            e.Property(x => x.SalaryMax).HasColumnType("decimal(18,0)");

            // Xóa mềm: loại khỏi mọi truy vấn
            e.HasQueryFilter(x => !x.IsDeleted);

            // Chỉ mục cho tìm kiếm / lọc (tiêu chí phản hồi < 2 giây)
            e.HasIndex(x => new { x.Status, x.IsDeleted, x.Deadline });

            // Ràng buộc miền giá trị và nghiệp vụ (mục 3.1.2)
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Jobs_Salary",
                    "[SalaryMin] IS NULL OR [SalaryMax] IS NULL OR [SalaryMin] <= [SalaryMax]");
                t.HasCheckConstraint("CK_Jobs_RejectReason",
                    "[Status] <> 'Rejected' OR ([RejectReason] IS NOT NULL AND LEN([RejectReason]) > 0)");
            });
        });

        // ---- JobApplication (R5, R6: Restrict, UQ(JobId, CandidateId)) ----
        // Lưu ý: Job có Query Filter và là đầu bắt buộc của quan hệ. Khi làm UC13
        // (Candidate xem hồ sơ kể cả tin đã xóa mềm) hãy dùng .IgnoreQueryFilters()
        // hoặc truy vấn thẳng từ DbSet<JobApplication>.
        b.Entity<JobApplication>(e =>
        {
            e.ToTable("Applications");

            e.HasOne(x => x.Job).WithMany(j => j.Applications)
             .HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Candidate).WithMany(u => u.Applications)
             .HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

            // Chống nộp trùng: mỗi tin chỉ nộp một lần
            e.HasIndex(x => new { x.JobId, x.CandidateId }).IsUnique();
        });
    }
}
