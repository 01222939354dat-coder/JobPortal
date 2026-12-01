using JobPortal.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JobPortal.Services
{
    public class CvPdfService
    {
        private const string TealMain = "#0e6b5e";
        private const string TealLight = "#f1f7f6";
        private const string AmberMain = "#e07a2f";
        private const string NavyDark = "#1b2a38";
        private const string TextDark = "#24303a";
        private const string TextMuted = "#556473";
        private const string BorderGray = "#dce4e8";

        static CvPdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
            QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
        }

        public byte[] GeneratePdf(CandidateCv cv, string? overrideTemplate = null, string? avatarDiskPath = null)
        {
            string template = NormalizeTemplate(overrideTemplate ?? cv.Template);
            byte[]? avatarBytes = null;
            if (!string.IsNullOrWhiteSpace(avatarDiskPath) && File.Exists(avatarDiskPath))
            {
                avatarBytes = File.ReadAllBytes(avatarDiskPath);
            }

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(template == "modern" ? 20 : 32);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily("Arial", "Segoe UI", "Lato").FontSize(10).FontColor(TextDark).LineHeight(1.35f));

                    page.Content().Column(col =>
                    {
                        if (template == "modern")
                        {
                            BuildModern(col, cv, avatarBytes);
                        }
                        else if (template == "classic")
                        {
                            BuildClassic(col, cv, avatarBytes);
                        }
                        else
                        {
                            BuildMinimal(col, cv, avatarBytes);
                        }
                    });
                });
            }).GeneratePdf();
        }

        public static string NormalizeTemplate(string? template)
        {
            return (template ?? "modern").Trim().ToLowerInvariant() switch
            {
                "classic" => "classic",
                "minimal" => "minimal",
                _ => "modern"
            };
        }

        private static void BuildModern(ColumnDescriptor root, CandidateCv cv, byte[]? avatarBytes)
        {
            // Header banner màu teal (có ảnh đại diện bên trái nếu có)
            root.Item().Background(TealMain).Padding(20).Row(row =>
            {
                if (avatarBytes != null)
                {
                    row.ConstantItem(72).Height(64).PaddingRight(12).AlignMiddle()
                        .Border(1.5f).BorderColor(Colors.White)
                        .Image(avatarBytes).FitArea();
                }

                row.RelativeItem().AlignMiddle().Column(h =>
                {
                    h.Item().Text(cv.FullName).FontSize(20).Bold().FontColor(Colors.White);
                    if (!string.IsNullOrWhiteSpace(cv.JobPosition))
                    {
                        h.Item().PaddingTop(2).Text(cv.JobPosition).FontSize(12).FontColor("#ffd08a").SemiBold();
                    }
                });
            });

            // Thân 2 cột
            root.Item().PaddingTop(14).Row(row =>
            {
                row.ConstantItem(185).Background(TealLight).Padding(14).Column(left =>
                {
                    left.Spacing(12);
                    AddContactBlock(left, cv, TealMain);
                    AddSection(left, "KỸ NĂNG", cv.Skills, TealMain);
                    AddSection(left, "NGOẠI NGỮ", cv.Languages, TealMain);
                    AddSection(left, "CHỨNG CHỈ", cv.Certifications, TealMain);
                });

                row.RelativeItem().PaddingLeft(16).PaddingTop(4).Column(right =>
                {
                    right.Spacing(14);
                    AddSection(right, "MỤC TIÊU NGHỀ NGHIỆP", cv.Summary, TealMain);
                    AddSection(right, "KINH NGHIỆM LÀM VIỆC", cv.Experience, TealMain);
                    AddSection(right, "DỰ ÁN NỔI BẬT", cv.Projects, TealMain);
                    AddSection(right, "HỌC VẤN", cv.Education, TealMain);
                });
            });
        }

        private static void BuildClassic(ColumnDescriptor root, CandidateCv cv, byte[]? avatarBytes)
        {
            root.Item().AlignCenter().Column(h =>
            {
                if (avatarBytes != null)
                {
                    h.Item().AlignCenter().PaddingBottom(8).Width(60).Height(60)
                        .Border(1).BorderColor(BorderGray)
                        .Image(avatarBytes).FitArea();
                }

                h.Item().AlignCenter().Text(cv.FullName.ToUpperInvariant()).FontSize(20).Bold().FontColor(NavyDark);
                if (!string.IsNullOrWhiteSpace(cv.JobPosition))
                {
                    h.Item().AlignCenter().PaddingTop(2).Text(cv.JobPosition).FontSize(11.5f).SemiBold().FontColor(TealMain);
                }

                string contactLine = string.Join("  |  ", BuildContactItems(cv));
                if (!string.IsNullOrWhiteSpace(contactLine))
                {
                    h.Item().AlignCenter().PaddingTop(6).Text(contactLine).FontSize(9).FontColor(TextMuted);
                }
            });

            root.Item().PaddingVertical(10).LineHorizontal(1.5f).LineColor(NavyDark);

            root.Item().Column(body =>
            {
                body.Spacing(12);
                AddSection(body, "MỤC TIÊU NGHỀ NGHIỆP", cv.Summary, NavyDark, withDivider: true);
                AddSection(body, "HỌC VẤN", cv.Education, NavyDark, withDivider: true);
                AddSection(body, "KINH NGHIỆM LÀM VIỆC", cv.Experience, NavyDark, withDivider: true);
                AddSection(body, "DỰ ÁN NỔI BẬT", cv.Projects, NavyDark, withDivider: true);
                AddSection(body, "KỸ NĂNG", cv.Skills, NavyDark, withDivider: true);
                AddSection(body, "CHỨNG CHỈ & GIẢI THƯỞNG", cv.Certifications, NavyDark, withDivider: true);
                AddSection(body, "NGOẠI NGỮ", cv.Languages, NavyDark, withDivider: true);
            });
        }

        private static void BuildMinimal(ColumnDescriptor root, CandidateCv cv, byte[]? avatarBytes)
        {
            root.Item().Row(row =>
            {
                row.RelativeItem().BorderLeft(4).BorderColor(AmberMain).PaddingLeft(14).AlignMiddle().Column(h =>
                {
                    h.Item().Text(cv.FullName).FontSize(21).Bold().FontColor(NavyDark);
                    if (!string.IsNullOrWhiteSpace(cv.JobPosition))
                    {
                        h.Item().PaddingTop(2).Text(cv.JobPosition).FontSize(11.5f).FontColor(AmberMain).SemiBold();
                    }

                    string contactLine = string.Join("   •   ", BuildContactItems(cv));
                    if (!string.IsNullOrWhiteSpace(contactLine))
                    {
                        h.Item().PaddingTop(6).Text(contactLine).FontSize(9).FontColor(TextMuted);
                    }
                });

                if (avatarBytes != null)
                {
                    row.ConstantItem(72).Height(62).PaddingLeft(12).AlignMiddle()
                        .Border(1).BorderColor(AmberMain)
                        .Image(avatarBytes).FitArea();
                }
            });

            root.Item().PaddingTop(16).Column(body =>
            {
                body.Spacing(13);
                AddSection(body, "Giới thiệu", cv.Summary, AmberMain);
                AddSection(body, "Kinh nghiệm làm việc", cv.Experience, AmberMain);
                AddSection(body, "Dự án nổi bật", cv.Projects, AmberMain);
                AddSection(body, "Học vấn", cv.Education, AmberMain);
                AddSection(body, "Kỹ năng", cv.Skills, AmberMain);
                AddSection(body, "Chứng chỉ & Giải thưởng", cv.Certifications, AmberMain);
                AddSection(body, "Ngoại ngữ", cv.Languages, AmberMain);
            });
        }

        private static void AddContactBlock(ColumnDescriptor col, CandidateCv cv, string accentColor)
        {
            var items = BuildContactItems(cv);
            if (items.Count == 0) return;

            col.Item().Column(sec =>
            {
                sec.Item().Text("THÔNG TIN LIÊN HỆ").FontSize(10).Bold().FontColor(accentColor);
                sec.Item().PaddingTop(2).PaddingBottom(4).LineHorizontal(0.8f).LineColor(BorderGray);
                foreach (string item in items)
                {
                    sec.Item().PaddingBottom(2).Text(item).FontSize(9.2f);
                }
            });
        }

        private static List<string> BuildContactItems(CandidateCv cv)
        {
            var list = new List<string>();
            if (!string.IsNullOrWhiteSpace(cv.Phone)) list.Add("ĐT: " + cv.Phone.Trim());
            if (!string.IsNullOrWhiteSpace(cv.Email)) list.Add("Email: " + cv.Email.Trim());
            if (!string.IsNullOrWhiteSpace(cv.Address)) list.Add("ĐC: " + cv.Address.Trim());
            if (cv.DateOfBirth.HasValue) list.Add("Ngày sinh: " + cv.DateOfBirth.Value.ToString("dd/MM/yyyy"));
            if (!string.IsNullOrWhiteSpace(cv.PortfolioUrl)) list.Add(cv.PortfolioUrl.Trim());
            return list;
        }

        private static void AddSection(ColumnDescriptor col, string title, string? content, string accentColor, bool withDivider = false)
        {
            if (string.IsNullOrWhiteSpace(content)) return;

            col.Item().Column(sec =>
            {
                sec.Item().Text(title).FontSize(10.5f).Bold().FontColor(accentColor);
                if (withDivider)
                {
                    sec.Item().PaddingTop(2).PaddingBottom(4).LineHorizontal(0.75f).LineColor(BorderGray);
                }
                else
                {
                    sec.Item().PaddingBottom(3);
                }

                var lines = content.Replace("\r\n", "\n").Split('\n');
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line))
                    {
                        sec.Item().Height(4);
                        continue;
                    }

                    if (line.StartsWith("- ") || line.StartsWith("• ") || line.StartsWith("* "))
                    {
                        string bulletText = line.Substring(2).Trim();
                        sec.Item().PaddingBottom(2).Row(r =>
                        {
                            r.ConstantItem(10).Text("•").FontColor(accentColor).Bold();
                            r.RelativeItem().Text(bulletText);
                        });
                    }
                    else
                    {
                        sec.Item().PaddingBottom(2).Text(line);
                    }
                }
            });
        }
    }
}
