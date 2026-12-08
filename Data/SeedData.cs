using JobPortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Data
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Employer = "Employer";
        public const string Candidate = "Candidate";
    }

    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider sp)
        {
            var db = sp.GetRequiredService<JobPortalContext>();
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
            var config = sp.GetRequiredService<IConfiguration>();

            // Nếu CSDL chưa có bảng AspNetRoles thì chạy Migrate để tạo bảng.
            // Nếu đang dùng EF Migrations thì chạy MigrateAsync() để tự cập nhật schema mới;
            // nếu DB tạo từ script SQL thủ công (chưa có __EFMigrationsHistory) thì chạy SQL idempotent.
            bool hasRoles = false;
            try
            {
                await db.Roles.AnyAsync();
                hasRoles = true;
            }
            catch
            {
                await db.Database.MigrateAsync();
            }

            if (hasRoles)
            {
                var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
                if (pending.Count > 0)
                {
                    // Chỉ chạy MigrateAsync khi migration khởi tạo (UpdateJobPortal) đã được áp trước đó
                    if (!pending.Any(m => m.Contains("UpdateJobPortal", StringComparison.OrdinalIgnoreCase)))
                    {
                        await db.Database.MigrateAsync();
                    }
                    else
                    {
                        await EnsureCandidateCvSchemaSqlAsync(db);
                        await EnsureEnterpriseBillingSchemaSqlAsync(db);
                    }
                }
            }

            // 1. Tạo 3 vai trò mặc định nếu chưa có
            string[] roleNames = { Roles.Admin, Roles.Employer, Roles.Candidate };
            foreach (string role in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 2. Tạo tài khoản Admin mặc định
            string adminEmail = config["Seed:AdminEmail"] ?? "admin@jobportal.local";
            string adminPassword = config["Seed:AdminPassword"] ?? "Admin@12345";

            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Quản trị viên",
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, Roles.Admin);
                }
            }

            // 3. Tạo danh mục Ngành nghề mẫu
            if (!db.Categories.Any())
            {
                db.Categories.Add(new Category { Name = "Công nghệ thông tin" });
                db.Categories.Add(new Category { Name = "Kế toán - Kiểm toán" });
                db.Categories.Add(new Category { Name = "Kinh doanh - Bán hàng" });
                db.Categories.Add(new Category { Name = "Marketing" });
                db.Categories.Add(new Category { Name = "Nhân sự" });
                db.Categories.Add(new Category { Name = "Thiết kế" });
                db.Categories.Add(new Category { Name = "Giáo dục" });
                db.SaveChanges();
            }

            // 4. Tạo danh mục Địa điểm mẫu
            if (!db.Locations.Any())
            {
                db.Locations.Add(new Location { Name = "TP. Hồ Chí Minh" });
                db.Locations.Add(new Location { Name = "Hà Nội" });
                db.Locations.Add(new Location { Name = "Đà Nẵng" });
                db.Locations.Add(new Location { Name = "Cần Thơ" });
                db.Locations.Add(new Location { Name = "Bình Dương" });
                db.Locations.Add(new Location { Name = "Làm việc từ xa" });
                db.SaveChanges();
            }

            // 5. Tạo dữ liệu mẫu Công ty, Tin tuyển dụng và Hồ sơ nếu DB còn trống
            if (!db.Companies.Any())
            {
                var emp1 = await CreateDemoUserAsync(userManager, "hr@fptsoft.demo", "Nguyễn Thị Lan", Roles.Employer, null);
                var emp2 = await CreateDemoUserAsync(userManager, "hr@vinatech.demo", "Trần Minh Khoa", Roles.Employer, null);
                var emp3 = await CreateDemoUserAsync(userManager, "hr@sunmedia.demo", "Lê Thu Hà", Roles.Employer, null);
                var emp4 = await CreateDemoUserAsync(userManager, "hr@greenfin.demo", "Phạm Quốc Bảo", Roles.Employer, null);
                var emp5 = await CreateDemoUserAsync(userManager, "hr@edubright.demo", "Võ Ngọc Anh", Roles.Employer, null);

                var c1 = new Company
                {
                    UserId = emp1.Id,
                    Name = "FPT Software Demo",
                    Description = "Công ty phần mềm cung cấp dịch vụ gia công và chuyển đổi số cho doanh nghiệp.",
                    Address = "Tòa nhà FPT, TP. Thủ Đức, TP. Hồ Chí Minh",
                    LogoPath = "e15c5a3c3c4b438b914f8b575905dc14.png",
                    CreatedAt = DateTime.Now.AddDays(-20)
                };
                var c2 = new Company
                {
                    UserId = emp2.Id,
                    Name = "VinaTech Solutions",
                    Description = "Đơn vị phát triển nền tảng thương mại điện tử và thanh toán trực tuyến.",
                    Address = "12 Nguyễn Huệ, Quận 1, TP. Hồ Chí Minh",
                    LogoPath = "logo-vinatech.png",
                    CreatedAt = DateTime.Now.AddDays(-20)
                };
                var c3 = new Company
                {
                    UserId = emp3.Id,
                    Name = "Sun Media Agency",
                    Description = "Agency truyền thông và marketing số phục vụ nhiều thương hiệu tiêu dùng.",
                    Address = "45 Láng Hạ, Đống Đa, Hà Nội",
                    LogoPath = "logo-sunmedia.png",
                    CreatedAt = DateTime.Now.AddDays(-20)
                };
                var c4 = new Company
                {
                    UserId = emp4.Id,
                    Name = "GreenFin Accounting",
                    Description = "Công ty dịch vụ kế toán, thuế và kiểm toán cho doanh nghiệp vừa và nhỏ.",
                    Address = "88 Bạch Đằng, Hải Châu, Đà Nẵng",
                    LogoPath = "logo-greenfin.png",
                    CreatedAt = DateTime.Now.AddDays(-20)
                };
                var c5 = new Company
                {
                    UserId = emp5.Id,
                    Name = "EduBright Center",
                    Description = "Trung tâm đào tạo ngoại ngữ và kỹ năng cho học sinh, sinh viên.",
                    Address = "27 Hùng Vương, Ninh Kiều, Cần Thơ",
                    LogoPath = "logo-edubright.png",
                    CreatedAt = DateTime.Now.AddDays(-20)
                };

                db.Companies.AddRange(c1, c2, c3, c4, c5);
                db.SaveChanges();

                int catIT = db.Categories.First(c => c.Name == "Công nghệ thông tin").Id;
                int catDesign = db.Categories.First(c => c.Name == "Thiết kế").Id;
                int catMkt = db.Categories.First(c => c.Name == "Marketing").Id;
                int catHR = db.Categories.First(c => c.Name == "Nhân sự").Id;
                int catAcc = db.Categories.First(c => c.Name == "Kế toán - Kiểm toán").Id;
                int catEdu = db.Categories.First(c => c.Name == "Giáo dục").Id;
                int catSales = db.Categories.First(c => c.Name == "Kinh doanh - Bán hàng").Id;

                int locHCM = db.Locations.First(l => l.Name == "TP. Hồ Chí Minh").Id;
                int locHN = db.Locations.First(l => l.Name == "Hà Nội").Id;
                int locDN = db.Locations.First(l => l.Name == "Đà Nẵng").Id;
                int locCT = db.Locations.First(l => l.Name == "Cần Thơ").Id;
                int locBD = db.Locations.First(l => l.Name == "Bình Dương").Id;
                int locRemote = db.Locations.First(l => l.Name == "Làm việc từ xa").Id;

                var job1 = new Job
                {
                    CompanyId = c1.Id,
                    CategoryId = catIT,
                    LocationId = locHCM,
                    Title = "Lập trình viên ASP.NET Core",
                    Description = "Phát triển và bảo trì hệ thống web trên nền tảng .NET 8, ASP.NET Core MVC và SQL Server.",
                    Requirements = "Tốt nghiệp chuyên ngành CNTT; nắm vững C#, Entity Framework Core, SQL Server.",
                    SalaryMin = 15000000,
                    SalaryMax = 25000000,
                    Deadline = DateTime.Today.AddDays(30),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-5),
                    UpdatedAt = DateTime.Now.AddDays(-4)
                };
                var job2 = new Job
                {
                    CompanyId = c1.Id,
                    CategoryId = catIT,
                    LocationId = locRemote,
                    Title = "Kỹ sư kiểm thử phần mềm (Tester)",
                    Description = "Viết test case và thực hiện kiểm thử chức năng cho các dự án web.",
                    Requirements = "Nắm vững quy trình kiểm thử; cẩn thận, tỉ mỉ.",
                    SalaryMin = 12000000,
                    SalaryMax = 18000000,
                    Deadline = DateTime.Today.AddDays(22),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-6),
                    UpdatedAt = DateTime.Now.AddDays(-5)
                };
                var job3 = new Job
                {
                    CompanyId = c2.Id,
                    CategoryId = catIT,
                    LocationId = locHCM,
                    Title = "Lập trình viên ReactJS / Frontend",
                    Description = "Xây dựng giao diện web thân thiện, tốc độ cao cho hệ thống thương mại điện tử.",
                    Requirements = "Thành thạo HTML5, CSS3, JavaScript và ReactJS.",
                    SalaryMin = 14000000,
                    SalaryMax = 22000000,
                    Deadline = DateTime.Today.AddDays(25),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-7),
                    UpdatedAt = DateTime.Now.AddDays(-6)
                };
                var job4 = new Job
                {
                    CompanyId = c2.Id,
                    CategoryId = catDesign,
                    LocationId = locHCM,
                    Title = "Chuyên viên thiết kế UI/UX",
                    Description = "Thiết kế wireframe và giao diện trên Figma cho ứng dụng web và di động.",
                    Requirements = "Sử dụng thành thạo Figma; có sản phẩm thực tế.",
                    SalaryMin = 13000000,
                    SalaryMax = 20000000,
                    Deadline = DateTime.Today.AddDays(18),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-8),
                    UpdatedAt = DateTime.Now.AddDays(-7)
                };
                var job5 = new Job
                {
                    CompanyId = c3.Id,
                    CategoryId = catMkt,
                    LocationId = locHN,
                    Title = "Chuyên viên Digital Marketing",
                    Description = "Lập kế hoạch và chạy các chiến dịch quảng cáo Google Ads, Facebook Ads.",
                    Requirements = "Có ít nhất 1 năm kinh nghiệm chạy quảng cáo số.",
                    SalaryMin = 11000000,
                    SalaryMax = 17000000,
                    Deadline = DateTime.Today.AddDays(20),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-9),
                    UpdatedAt = DateTime.Now.AddDays(-7)
                };
                var job6 = new Job
                {
                    CompanyId = c3.Id,
                    CategoryId = catHR,
                    LocationId = locHN,
                    Title = "Chuyên viên Tuyển dụng & Nhân sự",
                    Description = "Đăng tin tuyển dụng, sàng lọc CV và phối hợp phỏng vấn ứng viên.",
                    Requirements = "Giao tiếp tốt, có kinh nghiệm tuyển dụng khối văn phòng.",
                    SalaryMin = 10000000,
                    SalaryMax = 15000000,
                    Deadline = DateTime.Today.AddDays(15),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-10),
                    UpdatedAt = DateTime.Now.AddDays(-8)
                };
                var job7 = new Job
                {
                    CompanyId = c4.Id,
                    CategoryId = catAcc,
                    LocationId = locDN,
                    Title = "Kế toán tổng hợp",
                    Description = "Hạch toán chứng từ, lập báo cáo tài chính và kê khai thuế định kỳ.",
                    Requirements = "Tốt nghiệp chuyên ngành Kế toán; thành thạo Excel và MISA.",
                    SalaryMin = 11000000,
                    SalaryMax = 16000000,
                    Deadline = DateTime.Today.AddDays(28),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-11),
                    UpdatedAt = DateTime.Now.AddDays(-9)
                };
                var job8 = new Job
                {
                    CompanyId = c5.Id,
                    CategoryId = catEdu,
                    LocationId = locCT,
                    Title = "Giáo viên tiếng Anh giao tiếp",
                    Description = "Giảng dạy tiếng Anh giao tiếp cho học viên từ cơ bản đến nâng cao.",
                    Requirements = "IELTS 6.5 trở lên; phát âm chuẩn, nhiệt huyết.",
                    SalaryMin = 10000000,
                    SalaryMax = 18000000,
                    Deadline = DateTime.Today.AddDays(26),
                    Status = JobStatus.Approved,
                    CreatedAt = DateTime.Now.AddDays(-12),
                    UpdatedAt = DateTime.Now.AddDays(-10)
                };
                var job9 = new Job
                {
                    CompanyId = c1.Id,
                    CategoryId = catIT,
                    LocationId = locBD,
                    Title = "Thực tập sinh lập trình Web",
                    Description = "Tham gia đào tạo và hỗ trợ phát triển chức năng trong dự án thực tế.",
                    Requirements = "Sinh viên năm cuối ngành CNTT; biết cơ bản C# hoặc SQL.",
                    Deadline = DateTime.Today.AddDays(14),
                    Status = JobStatus.Pending,
                    CreatedAt = DateTime.Now.AddDays(-2),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                };
                var job10 = new Job
                {
                    CompanyId = c2.Id,
                    CategoryId = catSales,
                    LocationId = locHCM,
                    Title = "Nhân viên kinh doanh B2B",
                    Description = "Tìm kiếm khách hàng doanh nghiệp mới và tư vấn giải pháp thanh toán.",
                    Requirements = "Chủ động, có kỹ năng đàm phán và thuyết trình.",
                    SalaryMin = 10000000,
                    SalaryMax = 20000000,
                    Deadline = DateTime.Today.AddDays(19),
                    Status = JobStatus.Pending,
                    CreatedAt = DateTime.Now.AddDays(-1),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                };
                var job11 = new Job
                {
                    CompanyId = c3.Id,
                    CategoryId = catSales,
                    LocationId = locHN,
                    Title = "Cộng tác viên bán hàng trực tuyến",
                    Description = "Hỗ trợ trả lời tin nhắn khách hàng và chốt đơn qua fanpage.",
                    Requirements = "Chăm chỉ, có máy tính cá nhân.",
                    SalaryMin = 6000000,
                    SalaryMax = 9000000,
                    Deadline = DateTime.Today.AddDays(12),
                    Status = JobStatus.Rejected,
                    RejectReason = "Mô tả công việc còn sơ sài, vui lòng bổ sung thông tin thời gian làm việc và quyền lợi.",
                    CreatedAt = DateTime.Now.AddDays(-13),
                    UpdatedAt = DateTime.Now.AddDays(-11)
                };
                var job12 = new Job
                {
                    CompanyId = c4.Id,
                    CategoryId = catAcc,
                    LocationId = locDN,
                    Title = "Kế toán thanh toán (Đã tuyển đủ)",
                    Description = "Theo dõi công nợ phải thu, phải trả và đối chiếu chứng từ ngân hàng.",
                    Requirements = "Có kinh nghiệm 1 năm ở vị trí tương đương.",
                    SalaryMin = 10000000,
                    SalaryMax = 14000000,
                    Deadline = DateTime.Today.AddDays(5),
                    Status = JobStatus.Closed,
                    CreatedAt = DateTime.Now.AddDays(-20),
                    UpdatedAt = DateTime.Now.AddDays(-3)
                };

                db.Jobs.AddRange(job1, job2, job3, job4, job5, job6, job7, job8, job9, job10, job11, job12);
                db.SaveChanges();

                var cand1 = await CreateDemoUserAsync(userManager, "an.nguyen@demo.vn", "Nguyễn Văn An", Roles.Candidate, "0901234567");
                var cand2 = await CreateDemoUserAsync(userManager, "binh.tran@demo.vn", "Trần Thị Bình", Roles.Candidate, "0912345678");
                var cand3 = await CreateDemoUserAsync(userManager, "chi.le@demo.vn", "Lê Minh Chi", Roles.Candidate, "0923456789");

                db.Applications.Add(new Application
                {
                    JobId = job1.Id,
                    CandidateId = cand1.Id,
                    FullName = cand1.FullName,
                    Phone = "0901234567",
                    OriginalFileName = "CV_Nguyen_Van_An.pdf",
                    StoredFileName = "demo-cv-01.pdf",
                    Status = ApplicationStatus.Viewed,
                    AppliedAt = DateTime.Now.AddDays(-3),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                });
                db.Applications.Add(new Application
                {
                    JobId = job1.Id,
                    CandidateId = cand2.Id,
                    FullName = cand2.FullName,
                    Phone = "0912345678",
                    OriginalFileName = "CV_Tran_Thi_Binh.pdf",
                    StoredFileName = "demo-cv-02.pdf",
                    Status = ApplicationStatus.Accepted,
                    AppliedAt = DateTime.Now.AddDays(-4),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                });
                db.Applications.Add(new Application
                {
                    JobId = job1.Id,
                    CandidateId = cand3.Id,
                    FullName = cand3.FullName,
                    Phone = "0923456789",
                    OriginalFileName = "CV_Le_Minh_Chi.pdf",
                    StoredFileName = "demo-cv-03.pdf",
                    Status = ApplicationStatus.Submitted,
                    AppliedAt = DateTime.Now.AddDays(-1),
                    UpdatedAt = DateTime.Now.AddDays(-1)
                });
                db.Applications.Add(new Application
                {
                    JobId = job2.Id,
                    CandidateId = cand1.Id,
                    FullName = cand1.FullName,
                    Phone = "0901234567",
                    OriginalFileName = "CV_Nguyen_Van_An.pdf",
                    StoredFileName = "demo-cv-04.pdf",
                    Status = ApplicationStatus.Submitted,
                    AppliedAt = DateTime.Now.AddDays(-2),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                });
                db.Applications.Add(new Application
                {
                    JobId = job4.Id,
                    CandidateId = cand2.Id,
                    FullName = cand2.FullName,
                    Phone = "0912345678",
                    OriginalFileName = "CV_Tran_Thi_Binh.pdf",
                    StoredFileName = "demo-cv-05.pdf",
                    Status = ApplicationStatus.Rejected,
                    AppliedAt = DateTime.Now.AddDays(-5),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                });
                db.Applications.Add(new Application
                {
                    JobId = job12.Id,
                    CandidateId = cand3.Id,
                    FullName = cand3.FullName,
                    Phone = "0923456789",
                    OriginalFileName = "CV_Le_Minh_Chi.pdf",
                    StoredFileName = "demo-cv-06.pdf",
                    Status = ApplicationStatus.Accepted,
                    AppliedAt = DateTime.Now.AddDays(-10),
                    UpdatedAt = DateTime.Now.AddDays(-4)
                });

                db.SaveChanges();
            }

            // Cập nhật logo mẫu nếu các công ty demo hiện có trong CSDL chưa có logo
            var demoLogos = new Dictionary<string, string>
            {
                { "VinaTech Solutions", "logo-vinatech.png" },
                { "Sun Media Agency", "logo-sunmedia.png" },
                { "GreenFin Accounting", "logo-greenfin.png" },
                { "EduBright Center", "logo-edubright.png" }
            };
            bool updatedLogo = false;
            foreach (var item in demoLogos)
            {
                var comp = db.Companies.FirstOrDefault(c => c.Name == item.Key);
                if (comp != null && string.IsNullOrWhiteSpace(comp.LogoPath))
                {
                    comp.LogoPath = item.Value;
                    updatedLogo = true;
                }
            }
            if (updatedLogo)
            {
                db.SaveChanges();
            }

            // 6. Tạo 1 CV mẫu chuyên nghiệp cho ứng viên demo nếu chưa có CV nào
            var demoCand = await userManager.FindByEmailAsync("an.nguyen@demo.vn");
            if (demoCand != null && !await db.CandidateCvs.AnyAsync(c => c.CandidateId == demoCand.Id))
            {
                db.CandidateCvs.Add(new CandidateCv
                {
                    CandidateId = demoCand.Id,
                    Title = "CV Lập trình viên ASP.NET Core",
                    Template = "modern",
                    FullName = demoCand.FullName,
                    JobPosition = "Lập trình viên Backend .NET / ASP.NET Core",
                    Email = demoCand.Email,
                    Phone = demoCand.PhoneNumber ?? "0901234567",
                    Address = "Quận 8, TP. Hồ Chí Minh",
                    DateOfBirth = new DateTime(2004, 5, 18),
                    PortfolioUrl = "https://github.com/nguyenvanan-dev",
                    Summary = "Sinh viên năm 4 chuyên ngành Công nghệ Thông tin (ĐH Công Nghệ Sài Gòn) với nền tảng vững về C#, ASP.NET Core MVC, Entity Framework Core và SQL Server. Mong muốn tham gia đội ngũ phát triển phần mềm để đóng góp vào các sản phẩm web hiệu năng cao và tiếp tục nâng cao kỹ năng kiến trúc hệ thống.",
                    Skills = "- Ngôn ngữ: C#, SQL, JavaScript, HTML5, CSS3\n- Framework & Thư viện: ASP.NET Core 8 MVC, Entity Framework Core, Bootstrap 5, jQuery\n- Cơ sở dữ liệu: Microsoft SQL Server (thiết kế CSDL, T-SQL, tối ưu truy vấn)\n- Công cụ: Git, GitHub, Visual Studio 2022, Postman",
                    Education = "Đại học Công Nghệ Sài Gòn (STU) | 2022 - 2026\n- Chuyên ngành: Công nghệ Thông tin\n- GPA: 3.45 / 4.0",
                    Experience = "Thực tập sinh .NET Developer - Công ty Giải pháp Phần mềm ABC (06/2025 - 09/2025)\n- Tham gia phát triển module quản lý đơn hàng và báo cáo thống kê bằng ASP.NET Core MVC.\n- Phối hợp tối ưu câu truy vấn LINQ/SQL giúp giảm 30% thời gian tải danh sách.\n- Viết tài liệu kiểm thử chức năng và sửa lỗi theo phản hồi của QA.",
                    Projects = "Cổng thông tin Tuyển dụng & Việc làm JobPortal STU (Đồ án chuyên ngành)\n- Vai trò: Lập trình Full-stack (.NET 8, EF Core, SQL Server, ASP.NET Identity).\n- Chức năng: Phân quyền 3 vai trò, duyệt tin tuyển dụng, nộp và theo dõi CV, tìm kiếm & lọc đa điều kiện.",
                    Certifications = "- Chứng chỉ TOEIC 650 (2025)\n- Hoàn thành khóa học ASP.NET Core Web Development",
                    Languages = "Tiếng Việt (Bản ngữ), Tiếng Anh (Đọc hiểu tài liệu chuyên ngành, giao tiếp khá)",
                    IsDefault = true,
                    CreatedAt = DateTime.Now.AddDays(-2),
                    UpdatedAt = DateTime.Now.AddDays(-2)
                });
                await db.SaveChangesAsync();
            }

            await SeedEnterpriseBillingAsync(db);
        }

        private static async Task SeedEnterpriseBillingAsync(JobPortalContext db)
        {
            // 7. Tạo 3 gói dịch vụ mặc định (Free / Pro / Enterprise)
            if (!await db.ServicePlans.AnyAsync())
            {
                db.ServicePlans.AddRange(
                    new ServicePlan
                    {
                        Code = "FREE",
                        Name = "Gói Miễn phí",
                        Description = "Phù hợp doanh nghiệp nhỏ mới bắt đầu đăng tin tuyển dụng cơ bản.",
                        Price = 0,
                        DurationDays = 30,
                        MaxActiveJobs = 2,
                        MaxFeaturedJobs = 0,
                        FeaturedDays = 0,
                        MaxCvUnlocks = 0,
                        MaxAiUses = 2,
                        PriorityApproval = false,
                        IsActive = true,
                        DisplayOrder = 1
                    },
                    new ServicePlan
                    {
                        Code = "PRO",
                        Name = "Gói Pro",
                        Description = "Tăng tốc tuyển dụng với tin nổi bật ghim đầu trang, mở khóa kho CV và trợ lý AI HR.",
                        Price = 499000,
                        DurationDays = 30,
                        MaxActiveJobs = 10,
                        MaxFeaturedJobs = 3,
                        FeaturedDays = 7,
                        MaxCvUnlocks = 15,
                        MaxAiUses = 30,
                        PriorityApproval = true,
                        IsActive = true,
                        DisplayOrder = 2
                    },
                    new ServicePlan
                    {
                        Code = "ENTERPRISE",
                        Name = "Gói Enterprise",
                        Description = "Giải pháp toàn diện không giới hạn tin đăng, mở khóa kho CV và AI HR cho doanh nghiệp.",
                        Price = 1490000,
                        DurationDays = 30,
                        MaxActiveJobs = null,
                        MaxFeaturedJobs = 15,
                        FeaturedDays = 14,
                        MaxCvUnlocks = null,
                        MaxAiUses = null,
                        PriorityApproval = true,
                        IsActive = true,
                        DisplayOrder = 3
                    }
                );
                await db.SaveChangesAsync();
            }

            // 8. Seed dữ liệu demo gói dịch vụ, đơn thanh toán & tin nổi bật cho các công ty mẫu
            if (!await db.PaymentOrders.AnyAsync())
            {
                var proPlan = await db.ServicePlans.FirstOrDefaultAsync(p => p.Code == "PRO");
                var entPlan = await db.ServicePlans.FirstOrDefaultAsync(p => p.Code == "ENTERPRISE");
                var fpt = await db.Companies.FirstOrDefaultAsync(c => c.Name == "FPT Software Demo");
                var vina = await db.Companies.FirstOrDefaultAsync(c => c.Name == "VinaTech Solutions");

                if (proPlan != null && fpt != null)
                {
                    var now = DateTime.Now;
                    var paidOrder = new PaymentOrder
                    {
                        OrderCode = "JP202612010001",
                        CompanyId = fpt.Id,
                        ServicePlanId = proPlan.Id,
                        Amount = proPlan.Price,
                        PaymentMethod = "VietQR",
                        TransferContent = "JP202612010001 PRO",
                        TransferNote = "CK VCB FPT Software Demo",
                        Status = PaymentOrderStatus.Paid,
                        AdminNote = "Đã đối soát giao dịch hợp lệ.",
                        CreatedAt = now.AddDays(-5),
                        TransferredAt = now.AddDays(-5),
                        PaidAt = now.AddDays(-5)
                    };
                    db.PaymentOrders.Add(paidOrder);
                    await db.SaveChangesAsync();

                    if (!await db.CompanySubscriptions.AnyAsync(s => s.CompanyId == fpt.Id && s.Status == SubscriptionStatus.Active))
                    {
                        var sub = new CompanySubscription
                        {
                            CompanyId = fpt.Id,
                            ServicePlanId = proPlan.Id,
                            PaymentOrderId = paidOrder.Id,
                            StartDate = now.AddDays(-5),
                            EndDate = now.AddDays(25),
                            Status = SubscriptionStatus.Active,
                            MaxActiveJobs = proPlan.MaxActiveJobs,
                            MaxFeaturedJobs = proPlan.MaxFeaturedJobs,
                            FeaturedDays = proPlan.FeaturedDays,
                            MaxCvUnlocks = proPlan.MaxCvUnlocks,
                            MaxAiUses = proPlan.MaxAiUses,
                            PriorityApproval = proPlan.PriorityApproval,
                            FeaturedUsed = 1,
                            CvUnlocksUsed = 0,
                            AiUsesUsed = 2,
                            CreatedAt = now.AddDays(-5)
                        };
                        db.CompanySubscriptions.Add(sub);

                        var fptJob = await db.Jobs
                            .Where(j => j.CompanyId == fpt.Id && j.Status == JobStatus.Approved)
                            .OrderByDescending(j => j.CreatedAt)
                            .FirstOrDefaultAsync();
                        if (fptJob != null)
                        {
                            fptJob.IsFeatured = true;
                            fptJob.IsUrgent = true;
                            fptJob.IsPriorityReview = true;
                            fptJob.FeaturedUntil = now.AddDays(10);
                        }
                        await db.SaveChangesAsync();
                    }
                }

                if (entPlan != null && vina != null)
                {
                    var now = DateTime.Now;
                    db.PaymentOrders.Add(new PaymentOrder
                    {
                        OrderCode = "JP202612080002",
                        CompanyId = vina.Id,
                        ServicePlanId = entPlan.Id,
                        Amount = entPlan.Price,
                        PaymentMethod = "VietQR",
                        TransferContent = "JP202612080002 ENTERPRISE",
                        TransferNote = "CK VCB 9823412 - VinaTech",
                        Status = PaymentOrderStatus.WaitingConfirm,
                        CreatedAt = now.AddHours(-3),
                        TransferredAt = now.AddHours(-2)
                    });
                    await db.SaveChangesAsync();
                }
            }

            // 9. Đảm bảo kho CV công khai có dữ liệu mẫu cho tính năng Tìm ứng viên
            if (!await db.CandidateCvs.AnyAsync(c => c.IsPublic))
            {
                var anCv = await db.CandidateCvs.OrderBy(c => c.Id).FirstOrDefaultAsync();
                if (anCv != null)
                {
                    anCv.IsPublic = true;
                }

                var cand2 = await db.Users.FirstOrDefaultAsync(u => u.Email == "binh.tran@demo.vn");
                if (cand2 != null && !await db.CandidateCvs.AnyAsync(c => c.CandidateId == cand2.Id))
                {
                    db.CandidateCvs.Add(new CandidateCv
                    {
                        CandidateId = cand2.Id,
                        Title = "CV Frontend ReactJS & UI/UX",
                        Template = "modern",
                        FullName = cand2.FullName,
                        JobPosition = "Lập trình viên Frontend ReactJS / UI Designer",
                        Email = cand2.Email,
                        Phone = cand2.PhoneNumber ?? "0912345678",
                        Address = "Quận 1, TP. Hồ Chí Minh",
                        PortfolioUrl = "https://github.com/tranthibinh-ui",
                        Summary = "Lập trình viên Frontend với 1.5 năm kinh nghiệm xây dựng giao diện web Responsive bằng ReactJS, TypeScript và Figma.",
                        Skills = "- ReactJS, TypeScript, Next.js, HTML5, CSS3, Tailwind CSS, Bootstrap 5\n- Thiết kế UI/UX trên Figma, tối ưu trải nghiệm người dùng",
                        Education = "Đại học Công Nghệ Sài Gòn (STU) | 2021 - 2025\n- Chuyên ngành: Hệ thống thông tin",
                        Experience = "Frontend Developer - Studio Web Sáng Tạo (2024 - 2026)\n- Xây dựng trang thương mại điện tử và dashboard quản trị cho 6 khách hàng.",
                        Projects = "Hệ thống đặt lịch khám bệnh trực tuyến (React + .NET API)",
                        Languages = "Tiếng Việt, Tiếng Anh giao tiếp tốt",
                        IsDefault = true,
                        IsPublic = true,
                        CreatedAt = DateTime.Now.AddDays(-4),
                        UpdatedAt = DateTime.Now.AddDays(-1)
                    });
                }

                var cand3 = await db.Users.FirstOrDefaultAsync(u => u.Email == "chi.le@demo.vn");
                if (cand3 != null && !await db.CandidateCvs.AnyAsync(c => c.CandidateId == cand3.Id))
                {
                    db.CandidateCvs.Add(new CandidateCv
                    {
                        CandidateId = cand3.Id,
                        Title = "CV Kiểm thử phần mềm (QA / Tester)",
                        Template = "classic",
                        FullName = cand3.FullName,
                        JobPosition = "Kỹ sư kiểm thử phần mềm (QA / QC Tester)",
                        Email = cand3.Email,
                        Phone = cand3.PhoneNumber ?? "0923456789",
                        Address = "Quận Bình Thạnh, TP. Hồ Chí Minh",
                        Summary = "Ứng viên QA/Tester cẩn trọng, thành thạo viết test case, kiểm thử API với Postman và kiểm thử tự động cơ bản với Playwright.",
                        Skills = "- Manual Testing, Test Case, Bug Tracking (Jira), SQL Server\n- Postman API Testing, Playwright cơ bản, Kiểm thử hiệu năng JMeter",
                        Education = "Đại học Công Nghệ Sài Gòn (STU) | 2022 - 2026\n- Chuyên ngành: Công nghệ Phần mềm",
                        Experience = "QC Intern - Công ty Công nghệ Ánh Dương (05/2025 - 10/2025)\n- Thực hiện regression test và báo cáo hơn 120 lỗi giao diện/nghiệp vụ.",
                        Languages = "Tiếng Việt, Tiếng Anh (TOEIC 600)",
                        IsDefault = true,
                        IsPublic = true,
                        CreatedAt = DateTime.Now.AddDays(-3),
                        UpdatedAt = DateTime.Now.AddDays(-1)
                    });
                }

                await db.SaveChangesAsync();
            }
        }

        private static async Task EnsureEnterpriseBillingSchemaSqlAsync(JobPortalContext db)
        {
            const string sql = @"
IF COL_LENGTH(N'dbo.Companies', N'FreeAiUsesUsed') IS NULL
    ALTER TABLE dbo.Companies ADD FreeAiUsesUsed INT NOT NULL CONSTRAINT DF_Companies_FreeAiUsesUsed DEFAULT 0;
IF COL_LENGTH(N'dbo.Jobs', N'IsFeatured') IS NULL
    ALTER TABLE dbo.Jobs ADD IsFeatured BIT NOT NULL CONSTRAINT DF_Jobs_IsFeatured DEFAULT 0;
IF COL_LENGTH(N'dbo.Jobs', N'FeaturedUntil') IS NULL
    ALTER TABLE dbo.Jobs ADD FeaturedUntil DATETIME2 NULL;
IF COL_LENGTH(N'dbo.Jobs', N'IsUrgent') IS NULL
    ALTER TABLE dbo.Jobs ADD IsUrgent BIT NOT NULL CONSTRAINT DF_Jobs_IsUrgent DEFAULT 0;
IF COL_LENGTH(N'dbo.Jobs', N'IsPriorityReview') IS NULL
    ALTER TABLE dbo.Jobs ADD IsPriorityReview BIT NOT NULL CONSTRAINT DF_Jobs_IsPriorityReview DEFAULT 0;
IF COL_LENGTH(N'dbo.CandidateCvs', N'IsPublic') IS NULL
    ALTER TABLE dbo.CandidateCvs ADD IsPublic BIT NOT NULL CONSTRAINT DF_CandidateCvs_IsPublic DEFAULT 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Jobs_IsFeatured_FeaturedUntil' AND object_id = OBJECT_ID(N'dbo.Jobs'))
    CREATE INDEX IX_Jobs_IsFeatured_FeaturedUntil ON dbo.Jobs(IsFeatured, FeaturedUntil);
IF OBJECT_ID(N'dbo.ServicePlans') IS NULL
BEGIN
    CREATE TABLE dbo.ServicePlans (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ServicePlans PRIMARY KEY,
        Code NVARCHAR(30) NOT NULL,
        Name NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        Price DECIMAL(18,0) NOT NULL,
        DurationDays INT NOT NULL CONSTRAINT DF_ServicePlans_DurationDays DEFAULT 30,
        MaxActiveJobs INT NULL,
        MaxFeaturedJobs INT NOT NULL CONSTRAINT DF_ServicePlans_MaxFeaturedJobs DEFAULT 0,
        FeaturedDays INT NOT NULL CONSTRAINT DF_ServicePlans_FeaturedDays DEFAULT 0,
        MaxCvUnlocks INT NULL,
        MaxAiUses INT NULL,
        PriorityApproval BIT NOT NULL CONSTRAINT DF_ServicePlans_PriorityApproval DEFAULT 0,
        IsActive BIT NOT NULL CONSTRAINT DF_ServicePlans_IsActive DEFAULT 1,
        DisplayOrder INT NOT NULL CONSTRAINT DF_ServicePlans_DisplayOrder DEFAULT 0
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ServicePlans_Code' AND object_id = OBJECT_ID(N'dbo.ServicePlans'))
    CREATE UNIQUE INDEX IX_ServicePlans_Code ON dbo.ServicePlans(Code);
IF OBJECT_ID(N'dbo.PaymentOrders') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentOrders (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PaymentOrders PRIMARY KEY,
        OrderCode NVARCHAR(30) NOT NULL,
        CompanyId INT NOT NULL,
        ServicePlanId INT NOT NULL,
        Amount DECIMAL(18,0) NOT NULL,
        PaymentMethod NVARCHAR(30) NOT NULL CONSTRAINT DF_PaymentOrders_PaymentMethod DEFAULT N'VietQR',
        TransferContent NVARCHAR(100) NOT NULL,
        TransferNote NVARCHAR(300) NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_PaymentOrders_Status DEFAULT N'Pending',
        AdminNote NVARCHAR(500) NULL,
        ConfirmedByUserId NVARCHAR(450) NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PaymentOrders_CreatedAt DEFAULT GETDATE(),
        TransferredAt DATETIME2 NULL,
        PaidAt DATETIME2 NULL,
        CONSTRAINT FK_PaymentOrders_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_PaymentOrders_ServicePlans FOREIGN KEY (ServicePlanId) REFERENCES dbo.ServicePlans(Id) ON DELETE NO ACTION
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentOrders_OrderCode' AND object_id = OBJECT_ID(N'dbo.PaymentOrders'))
    CREATE UNIQUE INDEX IX_PaymentOrders_OrderCode ON dbo.PaymentOrders(OrderCode);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PaymentOrders_CompanyId_CreatedAt' AND object_id = OBJECT_ID(N'dbo.PaymentOrders'))
    CREATE INDEX IX_PaymentOrders_CompanyId_CreatedAt ON dbo.PaymentOrders(CompanyId, CreatedAt);
IF OBJECT_ID(N'dbo.CompanySubscriptions') IS NULL
BEGIN
    CREATE TABLE dbo.CompanySubscriptions (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CompanySubscriptions PRIMARY KEY,
        CompanyId INT NOT NULL,
        ServicePlanId INT NOT NULL,
        PaymentOrderId INT NULL,
        StartDate DATETIME2 NOT NULL,
        EndDate DATETIME2 NOT NULL,
        Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CompanySubscriptions_Status DEFAULT N'Active',
        MaxActiveJobs INT NULL,
        MaxFeaturedJobs INT NOT NULL CONSTRAINT DF_CompanySubscriptions_MaxFeaturedJobs DEFAULT 0,
        FeaturedDays INT NOT NULL CONSTRAINT DF_CompanySubscriptions_FeaturedDays DEFAULT 0,
        MaxCvUnlocks INT NULL,
        MaxAiUses INT NULL,
        PriorityApproval BIT NOT NULL CONSTRAINT DF_CompanySubscriptions_PriorityApproval DEFAULT 0,
        FeaturedUsed INT NOT NULL CONSTRAINT DF_CompanySubscriptions_FeaturedUsed DEFAULT 0,
        CvUnlocksUsed INT NOT NULL CONSTRAINT DF_CompanySubscriptions_CvUnlocksUsed DEFAULT 0,
        AiUsesUsed INT NOT NULL CONSTRAINT DF_CompanySubscriptions_AiUsesUsed DEFAULT 0,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_CompanySubscriptions_CreatedAt DEFAULT GETDATE(),
        CONSTRAINT FK_CompanySubscriptions_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_CompanySubscriptions_ServicePlans FOREIGN KEY (ServicePlanId) REFERENCES dbo.ServicePlans(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_CompanySubscriptions_PaymentOrders FOREIGN KEY (PaymentOrderId) REFERENCES dbo.PaymentOrders(Id) ON DELETE SET NULL
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CompanySubscriptions_CompanyId_Status_EndDate' AND object_id = OBJECT_ID(N'dbo.CompanySubscriptions'))
    CREATE INDEX IX_CompanySubscriptions_CompanyId_Status_EndDate ON dbo.CompanySubscriptions(CompanyId, Status, EndDate);
IF OBJECT_ID(N'dbo.CvUnlocks') IS NULL
BEGIN
    CREATE TABLE dbo.CvUnlocks (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CvUnlocks PRIMARY KEY,
        CompanyId INT NOT NULL,
        CandidateCvId INT NOT NULL,
        CompanySubscriptionId INT NULL,
        UnlockedAt DATETIME2 NOT NULL CONSTRAINT DF_CvUnlocks_UnlockedAt DEFAULT GETDATE(),
        CONSTRAINT FK_CvUnlocks_Companies FOREIGN KEY (CompanyId) REFERENCES dbo.Companies(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_CvUnlocks_CandidateCvs FOREIGN KEY (CandidateCvId) REFERENCES dbo.CandidateCvs(Id) ON DELETE CASCADE,
        CONSTRAINT FK_CvUnlocks_CompanySubscriptions FOREIGN KEY (CompanySubscriptionId) REFERENCES dbo.CompanySubscriptions(Id) ON DELETE SET NULL
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CvUnlocks_CompanyId_CandidateCvId' AND object_id = OBJECT_ID(N'dbo.CvUnlocks'))
    CREATE UNIQUE INDEX IX_CvUnlocks_CompanyId_CandidateCvId ON dbo.CvUnlocks(CompanyId, CandidateCvId);
";
            await db.Database.ExecuteSqlRawAsync(sql);
        }

        private static async Task EnsureCandidateCvSchemaSqlAsync(JobPortalContext db)
        {
            const string sql = @"
IF OBJECT_ID(N'dbo.CandidateCvs') IS NULL
BEGIN
    CREATE TABLE dbo.CandidateCvs (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CandidateCvs PRIMARY KEY,
        CandidateId    NVARCHAR(450)  NOT NULL,
        Title          NVARCHAR(150)  NOT NULL,
        Template       NVARCHAR(30)   NOT NULL CONSTRAINT DF_CandidateCvs_Template DEFAULT N'modern',
        FullName       NVARCHAR(100)  NOT NULL,
        JobPosition    NVARCHAR(120)  NULL,
        Email          NVARCHAR(150)  NULL,
        Phone          NVARCHAR(20)   NULL,
        Address        NVARCHAR(250)  NULL,
        DateOfBirth    DATETIME2      NULL,
        PortfolioUrl   NVARCHAR(250)  NULL,
        Summary        NVARCHAR(2000) NULL,
        Skills         NVARCHAR(2000) NULL,
        Education      NVARCHAR(3000) NULL,
        Experience     NVARCHAR(4000) NULL,
        Projects       NVARCHAR(4000) NULL,
        Certifications NVARCHAR(2000) NULL,
        Languages      NVARCHAR(500)  NULL,
        IsDefault      BIT            NOT NULL CONSTRAINT DF_CandidateCvs_IsDefault DEFAULT 0,
        CreatedAt      DATETIME2      NOT NULL CONSTRAINT DF_CandidateCvs_CreatedAt DEFAULT GETDATE(),
        UpdatedAt      DATETIME2      NOT NULL CONSTRAINT DF_CandidateCvs_UpdatedAt DEFAULT GETDATE(),
        CONSTRAINT FK_CandidateCvs_Users FOREIGN KEY (CandidateId) REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CandidateCvs_CandidateId' AND object_id = OBJECT_ID(N'dbo.CandidateCvs'))
    CREATE INDEX IX_CandidateCvs_CandidateId ON dbo.CandidateCvs(CandidateId);
IF COL_LENGTH(N'dbo.Applications', N'CandidateCvId') IS NULL
    ALTER TABLE dbo.Applications ADD CandidateCvId INT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Applications_CandidateCvId' AND object_id = OBJECT_ID(N'dbo.Applications'))
    CREATE INDEX IX_Applications_CandidateCvId ON dbo.Applications(CandidateCvId);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Applications_CandidateCvs')
    ALTER TABLE dbo.Applications ADD CONSTRAINT FK_Applications_CandidateCvs FOREIGN KEY (CandidateCvId) REFERENCES dbo.CandidateCvs(Id) ON DELETE SET NULL;
IF COL_LENGTH(N'dbo.CandidateCvs', N'AvatarPath') IS NULL
    ALTER TABLE dbo.CandidateCvs ADD AvatarPath NVARCHAR(120) NULL;
IF COL_LENGTH(N'dbo.CandidateCvs', N'UploadedOriginalFileName') IS NULL
    ALTER TABLE dbo.CandidateCvs ADD UploadedOriginalFileName NVARCHAR(255) NULL;
IF COL_LENGTH(N'dbo.CandidateCvs', N'UploadedStoredFileName') IS NULL
    ALTER TABLE dbo.CandidateCvs ADD UploadedStoredFileName NVARCHAR(100) NULL;
";
            await db.Database.ExecuteSqlRawAsync(sql);
        }

        private static async Task<ApplicationUser> CreateDemoUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string fullName,
            string role,
            string? phone)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user != null)
            {
                return user;
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.Now.AddDays(-25)
            };

            var result = await userManager.CreateAsync(user, "Demo@12345");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
            }

            return user;
        }
    }
}
