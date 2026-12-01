namespace JobPortal.Services
{
    public class FileStorageService
    {
        private readonly IWebHostEnvironment _env;

        public FileStorageService(IWebHostEnvironment env)
        {
            _env = env;
        }

        // Kiểm tra định dạng và dung lượng file CV (.pdf, .doc, .docx tối đa 5MB)
        public string? ValidateCv(IFormFile f)
        {
            if (f == null || f.Length == 0)
            {
                return "File CV không được để trống.";
            }

            string ext = Path.GetExtension(f.FileName).ToLower();
            if (ext != ".pdf" && ext != ".doc" && ext != ".docx")
            {
                return "CV chỉ chấp nhận định dạng .pdf, .doc hoặc .docx.";
            }

            if (f.Length > 5 * 1024 * 1024)
            {
                return "Dung lượng file CV không được vượt quá 5MB.";
            }

            return null;
        }

        // Kiểm tra định dạng và dung lượng file Logo (.jpg, .jpeg, .png tối đa 2MB)
        public string? ValidateLogo(IFormFile f)
        {
            if (f == null || f.Length == 0)
            {
                return "File logo không được để trống.";
            }

            string ext = Path.GetExtension(f.FileName).ToLower();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
            {
                return "Logo chỉ chấp nhận định dạng .jpg hoặc .png.";
            }

            if (f.Length > 2 * 1024 * 1024)
            {
                return "Dung lượng logo không được vượt quá 2MB.";
            }

            return null;
        }

        // Lưu CV vào thư mục App_Data/cv (ngoài wwwroot để bảo mật)
        public async Task<string> SaveCvAsync(IFormFile f)
        {
            string ext = Path.GetExtension(f.FileName).ToLower();
            string fileName = Guid.NewGuid().ToString("N") + ext;
            string folder = Path.Combine(_env.ContentRootPath, "App_Data", "cv");
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }

            return fileName;
        }

        // Lưu CV từ mảng byte (ví dụ PDF xuất từ hệ thống tạo CV) vào App_Data/cv
        public async Task<string> SaveCvBytesAsync(byte[] content, string extension = ".pdf")
        {
            string ext = extension.StartsWith(".") ? extension.ToLower() : "." + extension.ToLower();
            string fileName = Guid.NewGuid().ToString("N") + ext;
            string folder = Path.Combine(_env.ContentRootPath, "App_Data", "cv");
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, fileName);
            await File.WriteAllBytesAsync(fullPath, content);
            return fileName;
        }

        public string SanitizePdfFileName(string? title)
        {
            string raw = string.IsNullOrWhiteSpace(title) ? "CV_Ung_Vien" : title.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                raw = raw.Replace(c, '_');
            }
            raw = raw.Replace(' ', '_');
            if (raw.Length > 80)
            {
                raw = raw.Substring(0, 80);
            }
            return raw.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? raw : raw + ".pdf";
        }

        public string CvPath(string storedName)
        {
            return Path.Combine(_env.ContentRootPath, "App_Data", "cv", storedName);
        }

        public void DeleteCv(string storedName)
        {
            string path = CvPath(storedName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        // Tạo bản sao file CV trong App_Data/cv (dùng khi ứng tuyển từ CV đã tải lên)
        public async Task<string> CopyCvAsync(string sourceStoredName)
        {
            string src = CvPath(sourceStoredName);
            string ext = Path.GetExtension(sourceStoredName).ToLower();
            string newName = Guid.NewGuid().ToString("N") + ext;
            string dest = CvPath(newName);

            using (var srcStream = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var destStream = new FileStream(dest, FileMode.Create))
            {
                await srcStream.CopyToAsync(destStream);
            }

            return newName;
        }

        // Kiểm tra định dạng và dung lượng ảnh đại diện CV (.jpg, .jpeg, .png, .webp tối đa 2MB)
        public string? ValidateAvatar(IFormFile f)
        {
            if (f == null || f.Length == 0)
            {
                return "File ảnh đại diện không được để trống.";
            }

            string ext = Path.GetExtension(f.FileName).ToLower();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp")
            {
                return "Ảnh đại diện chỉ chấp nhận định dạng .jpg, .png hoặc .webp.";
            }

            if (f.Length > 2 * 1024 * 1024)
            {
                return "Dung lượng ảnh đại diện không được vượt quá 2MB.";
            }

            return null;
        }

        // Lưu ảnh đại diện CV vào wwwroot/uploads/avatars
        public async Task<string> SaveAvatarAsync(IFormFile f)
        {
            string ext = Path.GetExtension(f.FileName).ToLower();
            string fileName = Guid.NewGuid().ToString("N") + ext;
            string folder = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }

            return fileName;
        }

        public string? AvatarDiskPath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            return Path.Combine(_env.WebRootPath, "uploads", "avatars", Path.GetFileName(fileName));
        }

        public void DeleteAvatar(string? fileName)
        {
            string? path = AvatarDiskPath(fileName);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public string GetContentType(string fileName)
        {
            string ext = Path.GetExtension(fileName).ToLower();
            if (ext == ".pdf") return "application/pdf";
            if (ext == ".doc") return "application/msword";
            if (ext == ".docx") return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            return "application/octet-stream";
        }

        // Lưu Logo công ty vào thư mục wwwroot/uploads/logos
        public async Task<string> SaveLogoAsync(IFormFile f)
        {
            string ext = Path.GetExtension(f.FileName).ToLower();
            string fileName = Guid.NewGuid().ToString("N") + ext;
            string folder = Path.Combine(_env.WebRootPath, "uploads", "logos");
            Directory.CreateDirectory(folder);

            string fullPath = Path.Combine(folder, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await f.CopyToAsync(stream);
            }

            return fileName;
        }

        // Xóa logo cũ khi nhà tuyển dụng thay logo (bỏ qua ảnh demo mẫu)
        public void DeleteLogo(string? logoPath)
        {
            if (string.IsNullOrWhiteSpace(logoPath)) return;
            string fileName = Path.GetFileName(logoPath);
            if (fileName.StartsWith("logo-", StringComparison.OrdinalIgnoreCase)) return;

            string fullPath = Path.Combine(_env.WebRootPath, "uploads", "logos", fileName);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}
