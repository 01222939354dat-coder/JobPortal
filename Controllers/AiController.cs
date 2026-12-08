using System.Text;
using JobPortal.Models;
using JobPortal.Services;
using JobPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Controllers
{
    public class AiController : Controller
    {
        private readonly JobPortalContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly GeminiService _gemini;
        private readonly SubscriptionService _subscriptions;

        public AiController(
            JobPortalContext db,
            UserManager<ApplicationUser> userManager,
            GeminiService gemini,
            SubscriptionService subscriptions)
        {
            _db = db;
            _userManager = userManager;
            _gemini = gemini;
            _subscriptions = subscriptions;
        }

        [HttpGet]
        public IActionResult Status()
        {
            return Json(new { configured = _gemini.IsConfigured });
        }

        // 1. AI gợi ý / tối ưu nội dung CV cho Ứng viên
        [Authorize(Roles = "Candidate")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CvAssist([FromBody] AiCvAssistRequest req)
        {
            if (req == null)
            {
                return BadRequest(new { success = false, error = "Dữ liệu yêu cầu không hợp lệ." });
            }

            bool hasInput = !string.IsNullOrWhiteSpace(req.JobPosition) ||
                            !string.IsNullOrWhiteSpace(req.BackgroundNotes) ||
                            !string.IsNullOrWhiteSpace(req.Summary) ||
                            !string.IsNullOrWhiteSpace(req.Skills) ||
                            !string.IsNullOrWhiteSpace(req.Experience);

            if (!hasInput)
            {
                return BadRequest(new
                {
                    success = false,
                    error = "Vui lòng nhập ít nhất Vị trí ứng tuyển hoặc Ghi chú nhanh để AI có cơ sở viết CV."
                });
            }

            var result = await _gemini.GenerateCvContentAsync(req);
            if (!result.Success)
            {
                return Ok(new { success = false, error = result.Error });
            }

            return Ok(new { success = true, data = result.Data });
        }

        // 2. AI chấm điểm độ phù hợp CV với Tin tuyển dụng
        [Authorize(Roles = "Candidate")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JobMatch([FromBody] JobMatchRequest req)
        {
            if (req == null || req.JobId <= 0 || req.CvId <= 0)
            {
                return BadRequest(new { success = false, error = "Vui lòng chọn CV cần đánh giá." });
            }

            string uid = _userManager.GetUserId(User)!;
            var cv = await _db.CandidateCvs.FirstOrDefaultAsync(c => c.Id == req.CvId && c.CandidateId == uid);
            if (cv == null)
            {
                return NotFound(new { success = false, error = "Không tìm thấy CV thuộc tài khoản của bạn." });
            }

            if (cv.IsUploadedFile)
            {
                return Ok(new
                {
                    success = false,
                    error = "AI đánh giá độ phù hợp hiện hỗ trợ các CV tạo trực tuyến trên hệ thống. Hãy tạo hoặc chọn CV trực tuyến để phân tích chi tiết."
                });
            }

            var job = await _db.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .FirstOrDefaultAsync(j => j.Id == req.JobId && j.Status == JobStatus.Approved);

            if (job == null)
            {
                return NotFound(new { success = false, error = "Tin tuyển dụng không tồn tại hoặc chưa được duyệt." });
            }

            var result = await _gemini.EvaluateJobMatchAsync(cv, job);
            if (!result.Success)
            {
                return Ok(new { success = false, error = result.Error });
            }

            return Ok(new { success = true, data = result.Data });
        }

        // 3. AI hỗ trợ Nhà tuyển dụng đánh giá độ phù hợp hồ sơ ứng viên
        [Authorize(Roles = "Employer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmployerEvaluate([FromBody] EmployerEvaluateRequest req)
        {
            if (req == null || req.ApplicationId <= 0)
            {
                return BadRequest(new { success = false, error = "Hồ sơ không hợp lệ." });
            }

            string uid = _userManager.GetUserId(User)!;
            var app = await _db.Applications
                .IgnoreQueryFilters()
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Company)
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Category)
                .Include(a => a.Job)
                    .ThenInclude(j => j!.Location)
                .Include(a => a.CandidateCv)
                .FirstOrDefaultAsync(a => a.Id == req.ApplicationId);

            if (app == null || app.Job == null)
            {
                return NotFound(new { success = false, error = "Không tìm thấy hồ sơ ứng tuyển." });
            }

            if (app.Job.Company == null || app.Job.Company.UserId != uid)
            {
                return Forbid();
            }

            var quota = await _subscriptions.GetQuotaAsync(app.Job.Company.Id);
            if (!quota.CanUseAi)
            {
                return Ok(new
                {
                    success = false,
                    requireUpgrade = true,
                    remainingAi = 0,
                    error = $"Bạn đã dùng hết {quota.MaxAiUses} lượt AI HR của {quota.Plan.Name}. Vui lòng nâng cấp gói Pro hoặc Enterprise."
                });
            }

            if (app.CandidateCv == null || app.CandidateCv.IsUploadedFile)
            {
                return Ok(new
                {
                    success = false,
                    error = "Hồ sơ này nộp bằng file tải lên nên chưa hỗ trợ AI chấm điểm tự động."
                });
            }

            var result = await _gemini.EvaluateJobMatchAsync(app.CandidateCv, app.Job);
            if (!result.Success)
            {
                return Ok(new { success = false, error = result.Error });
            }

            var updatedQuota = await _subscriptions.ConsumeAiUseAsync(app.Job.Company.Id);
            return Ok(new { success = true, data = result.Data, remainingAi = updatedQuota.RemainingAiUses });
        }

        // 4. AI hỗ trợ Nhà tuyển dụng tạo nhanh Mô tả & Yêu cầu công việc (JD)
        [Authorize(Roles = "Employer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateJd([FromBody] AiJdRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Title))
            {
                return BadRequest(new { success = false, error = "Vui lòng nhập Tiêu đề công việc trước khi nhờ AI tạo JD." });
            }

            string uid = _userManager.GetUserId(User)!;
            var company = await _db.Companies.FirstOrDefaultAsync(c => c.UserId == uid);
            if (company == null)
            {
                return Ok(new { success = false, error = "Vui lòng hoàn tất hồ sơ công ty trước khi sử dụng AI HR." });
            }

            var quota = await _subscriptions.GetQuotaAsync(company.Id);
            if (!quota.CanUseAi)
            {
                return Ok(new
                {
                    success = false,
                    requireUpgrade = true,
                    remainingAi = 0,
                    error = $"Bạn đã dùng hết {quota.MaxAiUses} lượt AI HR của {quota.Plan.Name}. Vui lòng nâng cấp gói Pro hoặc Enterprise."
                });
            }

            var result = await _gemini.GenerateJobDescriptionAsync(req);
            if (!result.Success)
            {
                return Ok(new { success = false, error = result.Error });
            }

            var updatedQuota = await _subscriptions.ConsumeAiUseAsync(company.Id);
            return Ok(new { success = true, data = result.Data, remainingAi = updatedQuota.RemainingAiUses });
        }

        // 4. AI Trợ lý tư vấn tìm việc (widget chat nổi toàn trang)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Chat([FromBody] AiChatRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Message))
            {
                return BadRequest(new { success = false, error = "Vui lòng nhập câu hỏi." });
            }

            string message = req.Message.Trim();
            if (message.Length > 1000)
            {
                message = message.Substring(0, 1000);
            }

            string contextSummary = await BuildChatContextAsync(message);
            var history = req.History ?? new List<ChatTurn>();

            var result = await _gemini.ChatCareerAssistantAsync(message, history, contextSummary);
            if (!result.Success)
            {
                return Ok(new { success = false, error = result.Error });
            }

            return Ok(new { success = true, reply = result.Data });
        }

        private async Task<string> BuildChatContextAsync(string userMessage)
        {
            var openJobs = await _db.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Location)
                .Where(j => j.Status == JobStatus.Approved && j.Deadline >= DateTime.Today)
                .OrderByDescending(j => j.CreatedAt)
                .Take(30)
                .ToListAsync();

            var keywords = userMessage.ToLowerInvariant()
                .Split(new[] { ' ', ',', '.', '?', '!', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 2)
                .Distinct()
                .ToList();

            var rankedJobs = openJobs
                .Select(j =>
                {
                    string hay = $"{j.Title} {j.Category?.Name} {j.Location?.Name} {j.Company?.Name} {j.Requirements}".ToLowerInvariant();
                    int score = keywords.Count(k => hay.Contains(k));
                    return new { Job = j, Score = score };
                })
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.Job.CreatedAt)
                .Take(10)
                .Select(x => x.Job)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"Tổng số tin đang mở gần đây: {openJobs.Count}. Danh sách tin tiêu biểu:");
            foreach (var j in rankedJobs)
            {
                sb.AppendLine(
                    $"- [ID {j.Id}] {j.Title} | Công ty: {j.Company?.Name} | Ngành: {j.Category?.Name} | Nơi làm việc: {j.Location?.Name} | Lương: {j.SalaryText} | Link: /Jobs/Details/{j.Id}");
            }

            if (User.IsInRole("Candidate"))
            {
                string? uid = _userManager.GetUserId(User);
                if (uid != null)
                {
                    var cv = await _db.CandidateCvs
                        .Where(c => c.CandidateId == uid)
                        .OrderByDescending(c => c.IsDefault)
                        .ThenByDescending(c => c.UpdatedAt)
                        .FirstOrDefaultAsync();

                    if (cv != null)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"Hồ sơ CV mặc định của ứng viên đang trò chuyện: Vị trí '{cv.JobPosition}', Kỹ năng: {cv.Skills}");
                    }
                }
            }

            return sb.ToString();
        }
    }
}
