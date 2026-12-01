# JobPortal STU — Cổng thông tin Tuyển dụng & Việc làm

Đồ án chuyên ngành Công nghệ Thông tin — Trường Đại học Công Nghệ Sài Gòn (STU).  
Xây dựng trên nền tảng **ASP.NET Core 8 MVC**, **Entity Framework Core 8**, **SQL Server**, **ASP.NET Core Identity**, **QuestPDF** và **Google Gemini API**.

---

## Tính năng chính

### 1. Khách & Ứng viên (`Candidate`)
- Tìm kiếm, lọc việc làm theo từ khóa, ngành nghề, địa điểm, mức lương, sắp xếp và phân trang.
- **Tạo & Quản lý CV trực tuyến (`CV của tôi`):**
  - Tạo nhiều phiên bản CV, tải **ảnh đại diện** (`.jpg`, `.png`, `.webp`), **xem trước trực tiếp**, chuyển đổi 3 mẫu thiết kế (*Hiện đại, Cổ điển, Tối giản*) và **xuất file PDF** chuẩn A4.
  - **Tải lên file CV có sẵn** (`.pdf`, `.doc`, `.docx`), đổi tên / thay file, đặt mặc định.
- Ứng tuyển nhanh bằng CV trực tuyến, CV tải lên sẵn hoặc tải file mới; theo dõi trạng thái hồ sơ (*Đã nộp, Đã xem, Chấp nhận, Từ chối*).

### 2. Nhà tuyển dụng (`Employer`)
- Quản lý hồ sơ & logo công ty; đăng tin, sửa/đóng/xóa mềm tin tuyển dụng.
- Xem trực tiếp CV ứng viên (tự động chuyển *Đã nộp → Đã xem*), tải CV và duyệt/từ chối hồ sơ.

### 3. Quản trị viên (`Admin`)
- Kiểm duyệt tin tuyển dụng (*Chờ duyệt → Duyệt / Từ chối kèm lý do*).
- Quản lý danh mục Ngành nghề, Địa điểm và khóa/mở khóa tài khoản người dùng.

### 4. Tích hợp Google Gemini AI
- **AI tạo & tối ưu nội dung CV:** sinh bản nháp đầy đủ hoặc viết lại chuyên nghiệp hơn.
- **AI đánh giá độ phù hợp (Job Match):** chấm điểm % và gợi ý cải thiện giữa CV với tin tuyển dụng.
- **AI sàng lọc ứng viên cho HR:** đánh giá nhanh hồ sơ ứng viên ngay trong trang quản lý ứng tuyển.
- **AI tạo Mô tả & Yêu cầu công việc (JD):** hỗ trợ nhà tuyển dụng soạn tin nhanh.
- **Widget Trợ lý AI:** hỏi đáp tìm việc, tư vấn CV dựa trên danh sách tin đang mở thực tế trong CSDL.

---

## Hướng dẫn cài đặt & chạy dự án

### 1. Cấu hình cơ sở dữ liệu (SQL Server)
Kiểm tra chuỗi kết nối `ConnectionStrings:DefaultConnection` trong `appsettings.Development.json`.  
Ứng dụng tự động kiểm tra và khởi tạo dữ liệu mẫu qua `SeedData` khi khởi động (hoặc chạy lần lượt `01_JobPortal_Schema.sql`, `02_JobPortal_DemoData.sql`, `03_AddCandidateCvs.sql`, `04_AddCvAvatarAndUpload.sql` trong SSMS, hoặc dùng `dotnet ef database update` trên CSDL trống).

### 2. Cấu hình Google Gemini API Key (khuyến nghị dùng User Secrets)
```powershell
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GEMINI_API_KEY" --project JobPortal.csproj
```
*(Hệ thống mặc định dùng model `gemini-3.5-flash-lite` và tự động fallback sang `gemini-3.1-flash-lite` → `gemini-4-hydrogen` khi gặp giới hạn Free Tier 429/503.)*

### 3. Chạy ứng dụng
```powershell
dotnet run --project JobPortal.csproj --launch-profile http
```
Truy cập mặc định: `http://localhost:5041`

---

## Tài khoản mẫu (Demo)

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Quản trị viên (`Admin`) | `admin@jobportal.local` | `Admin@12345` |
| Nhà tuyển dụng (`Employer`) | `hr@fptsoft.demo` | `Demo@12345` |
| Ứng viên (`Candidate`) | `an.nguyen@demo.vn` | `Demo@12345` |
