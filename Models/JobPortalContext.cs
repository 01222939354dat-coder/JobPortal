using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Models
{
    public class JobPortalContext : IdentityDbContext<ApplicationUser>
    {
        public JobPortalContext() { }

        public JobPortalContext(DbContextOptions<JobPortalContext> options) : base(options) { }

        public DbSet<Company> Companies { get; set; } = null!;
        public DbSet<Category> Categories { get; set; } = null!;
        public DbSet<Location> Locations { get; set; } = null!;
        public DbSet<Job> Jobs { get; set; } = null!;
        public DbSet<Application> Applications { get; set; } = null!;
        public DbSet<CandidateCv> CandidateCvs { get; set; } = null!;
        public DbSet<ServicePlan> ServicePlans { get; set; } = null!;
        public DbSet<CompanySubscription> CompanySubscriptions { get; set; } = null!;
        public DbSet<PaymentOrder> PaymentOrders { get; set; } = null!;
        public DbSet<CvUnlock> CvUnlocks { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(
                    "Server=NGUYEN\\MSSQLSERVER01;Database=JobPortal;Trusted_Connection=True;TrustServerCertificate=True;");
            }
        }

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            b.Entity<Company>(e =>
            {
                e.HasIndex(x => x.UserId).IsUnique();
                e.HasOne(x => x.User)
                 .WithOne(u => u.Company)
                 .HasForeignKey<Company>(x => x.UserId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            b.Entity<Category>(e => e.HasIndex(x => x.Name).IsUnique());
            b.Entity<Location>(e => e.HasIndex(x => x.Name).IsUnique());

            b.Entity<Job>(e =>
            {
                e.Property(x => x.SalaryMin).HasColumnType("decimal(18,0)").HasPrecision(18, 0);
                e.Property(x => x.SalaryMax).HasColumnType("decimal(18,0)").HasPrecision(18, 0);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(x => new { x.Status, x.IsDeleted, x.Deadline });
                e.HasIndex(x => new { x.IsFeatured, x.FeaturedUntil });

                e.HasOne(x => x.Company)
                 .WithMany(c => c.Jobs)
                 .HasForeignKey(x => x.CompanyId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Category)
                 .WithMany(c => c.Jobs)
                 .HasForeignKey(x => x.CategoryId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Location)
                 .WithMany(l => l.Jobs)
                 .HasForeignKey(x => x.LocationId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasQueryFilter(x => !x.IsDeleted);

                e.ToTable("Jobs", t =>
                {
                    t.HasCheckConstraint("CK_Jobs_Salary",
                        "[SalaryMin] IS NULL OR [SalaryMax] IS NULL OR [SalaryMin] <= [SalaryMax]");
                    t.HasCheckConstraint("CK_Jobs_RejectReason",
                        "[Status] <> 'Rejected' OR ([RejectReason] IS NOT NULL AND LEN([RejectReason]) > 0)");
                });
            });

            b.Entity<Application>(e =>
            {
                e.ToTable("Applications");
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(x => new { x.JobId, x.CandidateId }).IsUnique();

                e.HasOne(x => x.Job)
                 .WithMany(j => j.Applications)
                 .HasForeignKey(x => x.JobId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.Candidate)
                 .WithMany(u => u.Applications)
                 .HasForeignKey(x => x.CandidateId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.CandidateCv)
                 .WithMany()
                 .HasForeignKey(x => x.CandidateCvId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            b.Entity<CandidateCv>(e =>
            {
                e.ToTable("CandidateCvs");
                e.HasIndex(x => x.CandidateId);

                e.HasOne(x => x.Candidate)
                 .WithMany(u => u.Cvs)
                 .HasForeignKey(x => x.CandidateId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            b.Entity<ServicePlan>(e =>
            {
                e.ToTable("ServicePlans");
                e.HasIndex(x => x.Code).IsUnique();
                e.Property(x => x.Price).HasColumnType("decimal(18,0)").HasPrecision(18, 0);
            });

            b.Entity<PaymentOrder>(e =>
            {
                e.ToTable("PaymentOrders");
                e.HasIndex(x => x.OrderCode).IsUnique();
                e.HasIndex(x => new { x.CompanyId, x.CreatedAt });
                e.Property(x => x.Amount).HasColumnType("decimal(18,0)").HasPrecision(18, 0);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

                e.HasOne(x => x.Company)
                 .WithMany(c => c.PaymentOrders)
                 .HasForeignKey(x => x.CompanyId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.ServicePlan)
                 .WithMany()
                 .HasForeignKey(x => x.ServicePlanId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            b.Entity<CompanySubscription>(e =>
            {
                e.ToTable("CompanySubscriptions");
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.HasIndex(x => new { x.CompanyId, x.Status, x.EndDate });

                e.HasOne(x => x.Company)
                 .WithMany(c => c.Subscriptions)
                 .HasForeignKey(x => x.CompanyId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.ServicePlan)
                 .WithMany()
                 .HasForeignKey(x => x.ServicePlanId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.PaymentOrder)
                 .WithMany()
                 .HasForeignKey(x => x.PaymentOrderId)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            b.Entity<CvUnlock>(e =>
            {
                e.ToTable("CvUnlocks");
                e.HasIndex(x => new { x.CompanyId, x.CandidateCvId }).IsUnique();

                e.HasOne(x => x.Company)
                 .WithMany(c => c.CvUnlocks)
                 .HasForeignKey(x => x.CompanyId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(x => x.CandidateCv)
                 .WithMany()
                 .HasForeignKey(x => x.CandidateCvId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.CompanySubscription)
                 .WithMany()
                 .HasForeignKey(x => x.CompanySubscriptionId)
                 .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
