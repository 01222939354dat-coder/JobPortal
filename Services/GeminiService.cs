using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using JobPortal.Models;
using JobPortal.ViewModels;

namespace JobPortal.Services
{
    public class GeminiService
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly List<string> _models;
        private readonly string _baseUrl;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public GeminiService(HttpClient http, IConfiguration config)
        {
            _http = http;
            _apiKey = config["Gemini:ApiKey"]?.Trim() ?? string.Empty;
            string primaryModel = string.IsNullOrWhiteSpace(config["Gemini:Model"])
                ? "gemini-3.5-flash-lite"
                : config["Gemini:Model"]!.Trim();

            var configuredFallbacks = config.GetSection("Gemini:FallbackModels").Get<string[]>();
            var fallbackList = (configuredFallbacks != null && configuredFallbacks.Length > 0)
                ? configuredFallbacks
                : new[] { "gemini-3.1-flash-lite", "gemini-4-hydrogen" };

            _models = new[] { primaryModel }
                .Concat(fallbackList)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Select(m => m.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            _baseUrl = string.IsNullOrWhiteSpace(config["Gemini:BaseUrl"])
                ? "https://generativelanguage.googleapis.com/v1/interactions"
                : config["Gemini:BaseUrl"]!.Trim();
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

        public async Task<AiResult<CvDraftSuggestion>> GenerateCvContentAsync(AiCvAssistRequest req)
        {
            string systemInstruction =
                "Bạn là chuyên gia tư vấn nhân sự và viết CV tại Việt Nam. " +
                "Hãy trả về DUY NHẤT một đối tượng JSON hợp lệ (không giải thích thêm) gồm đúng 7 khóa chuỗi: " +
                "summary, skills, education, experience, projects, certifications, languages. " +
                "Viết bằng tiếng Việt tự nhiên, chuyên nghiệp, súc tích, dùng gạch đầu dòng '- ' cho các danh sách. " +
                "Không bịa đặt thông tin bằng cấp/công ty sai sự thật nếu người dùng chưa nêu rõ (có thể để gợi ý khung mẫu trong ngoặc vuông [..]).";

            string modeDesc = string.Equals(req.Mode, "improve", StringComparison.OrdinalIgnoreCase)
                ? "Hãy viết lại và tối ưu các mục CV hiện có cho chuyên nghiệp, rõ thành tích và chuẩn nhà tuyển dụng hơn."
                : "Hãy tạo bản nháp nội dung CV đầy đủ dựa trên vị trí ứng tuyển và thông tin nền tảng bên dưới.";

            var prompt = new StringBuilder();
            prompt.AppendLine(modeDesc);
            prompt.AppendLine($"Vị trí ứng tuyển: {req.JobPosition ?? "(chưa rõ)"}");
            if (!string.IsNullOrWhiteSpace(req.BackgroundNotes))
                prompt.AppendLine($"Ghi chú thông tin của ứng viên: {req.BackgroundNotes}");
            if (!string.IsNullOrWhiteSpace(req.Summary))
                prompt.AppendLine($"Mục tiêu hiện tại: {req.Summary}");
            if (!string.IsNullOrWhiteSpace(req.Skills))
                prompt.AppendLine($"Kỹ năng hiện tại: {req.Skills}");
            if (!string.IsNullOrWhiteSpace(req.Education))
                prompt.AppendLine($"Học vấn hiện tại: {req.Education}");
            if (!string.IsNullOrWhiteSpace(req.Experience))
                prompt.AppendLine($"Kinh nghiệm hiện tại: {req.Experience}");
            if (!string.IsNullOrWhiteSpace(req.Projects))
                prompt.AppendLine($"Dự án hiện tại: {req.Projects}");
            if (!string.IsNullOrWhiteSpace(req.Certifications))
                prompt.AppendLine($"Chứng chỉ hiện tại: {req.Certifications}");
            if (!string.IsNullOrWhiteSpace(req.Languages))
                prompt.AppendLine($"Ngoại ngữ hiện tại: {req.Languages}");

            var call = await CallGeminiAsync(systemInstruction, prompt.ToString());
            if (!call.Success)
                return AiResult<CvDraftSuggestion>.Fail(call.Error!);

            var parsed = DeserializeAiJson<CvDraftSuggestion>(call.Data!);
            if (parsed == null)
                return AiResult<CvDraftSuggestion>.Fail("AI trả về định dạng chưa hợp lệ, vui lòng thử lại.");

            return AiResult<CvDraftSuggestion>.Ok(parsed);
        }

        public async Task<AiResult<JobMatchResult>> EvaluateJobMatchAsync(CandidateCv cv, Job job)
        {
            string systemInstruction =
                "Bạn là chuyên gia tuyển dụng kỹ thuật tại Việt Nam. " +
                "So sánh CV ứng viên với tin tuyển dụng và trả về DUY NHẤT JSON hợp lệ với đúng các khóa: " +
                "score (số nguyên từ 0 đến 100), summary (chuỗi nhận xét 2-3 câu tiếng Việt), " +
                "matchedSkills (mảng chuỗi tối đa 6 điểm phù hợp), " +
                "missingSkills (mảng chuỗi tối đa 6 kỹ năng/kinh nghiệm còn thiếu), " +
                "suggestions (mảng chuỗi 3-4 gợi ý cụ thể để cải thiện CV cho vị trí này).";

            var prompt = new StringBuilder();
            prompt.AppendLine("=== TIN TUYỂN DỤNG ===");
            prompt.AppendLine($"Tiêu đề: {job.Title}");
            prompt.AppendLine($"Công ty: {job.Company?.Name}");
            prompt.AppendLine($"Ngành nghề: {job.Category?.Name} | Địa điểm: {job.Location?.Name}");
            prompt.AppendLine($"Mô tả: {job.Description}");
            prompt.AppendLine($"Yêu cầu: {job.Requirements}");
            prompt.AppendLine();
            prompt.AppendLine("=== CV ỨNG VIÊN ===");
            prompt.AppendLine($"Vị trí mong muốn: {cv.JobPosition}");
            prompt.AppendLine($"Mục tiêu: {cv.Summary}");
            prompt.AppendLine($"Kỹ năng: {cv.Skills}");
            prompt.AppendLine($"Học vấn: {cv.Education}");
            prompt.AppendLine($"Kinh nghiệm: {cv.Experience}");
            prompt.AppendLine($"Dự án: {cv.Projects}");
            prompt.AppendLine($"Chứng chỉ: {cv.Certifications}");
            prompt.AppendLine($"Ngoại ngữ: {cv.Languages}");

            var call = await CallGeminiAsync(systemInstruction, prompt.ToString());
            if (!call.Success)
                return AiResult<JobMatchResult>.Fail(call.Error!);

            var parsed = DeserializeAiJson<JobMatchResult>(call.Data!);
            if (parsed == null)
                return AiResult<JobMatchResult>.Fail("Không thể phân tích kết quả đánh giá từ AI.");

            parsed.Score = Math.Clamp(parsed.Score, 0, 100);
            return AiResult<JobMatchResult>.Ok(parsed);
        }

        public async Task<AiResult<JdSuggestion>> GenerateJobDescriptionAsync(AiJdRequest req)
        {
            string systemInstruction =
                "Bạn là chuyên viên nhân sự (HR) chuyên nghiệp tại Việt Nam. " +
                "Hãy trả về DUY NHẤT một đối tượng JSON hợp lệ gồm đúng 2 khóa chuỗi: description và requirements. " +
                "Viết bằng tiếng Việt rõ ràng, mạch lạc, dùng gạch đầu dòng '- ' cho từng ý. " +
                "description gồm nhiệm vụ chính và quyền lợi; requirements gồm yêu cầu chuyên môn, kỹ năng và thái độ.";

            var prompt = new StringBuilder();
            prompt.AppendLine($"Tiêu đề vị trí: {req.Title}");
            if (!string.IsNullOrWhiteSpace(req.CategoryName))
                prompt.AppendLine($"Ngành nghề: {req.CategoryName}");
            if (!string.IsNullOrWhiteSpace(req.LocationName))
                prompt.AppendLine($"Địa điểm làm việc: {req.LocationName}");
            if (!string.IsNullOrWhiteSpace(req.SalaryText))
                prompt.AppendLine($"Mức lương dự kiến: {req.SalaryText}");
            if (!string.IsNullOrWhiteSpace(req.Notes))
                prompt.AppendLine($"Ghi chú thêm từ nhà tuyển dụng: {req.Notes}");

            var call = await CallGeminiAsync(systemInstruction, prompt.ToString());
            if (!call.Success)
                return AiResult<JdSuggestion>.Fail(call.Error!);

            var parsed = DeserializeAiJson<JdSuggestion>(call.Data!);
            if (parsed == null)
                return AiResult<JdSuggestion>.Fail("AI trả về định dạng JD chưa hợp lệ, vui lòng thử lại.");

            return AiResult<JdSuggestion>.Ok(parsed);
        }

        public async Task<AiResult<string>> ChatCareerAssistantAsync(
            string message,
            List<ChatTurn> history,
            string contextSummary)
        {
            string systemInstruction =
                "Bạn là Trợ lý AI của cổng việc làm JobPortal STU (Trường ĐH Công Nghệ Sài Gòn). " +
                "Trả lời ngắn gọn, thân thiện, thực tế bằng tiếng Việt. " +
                "Khi gợi ý việc làm trên hệ thống, CHỈ nêu các tin có trong dữ liệu ngữ cảnh được cung cấp bên dưới kèm đúng đường dẫn dạng /Jobs/Details/{Id}, tuyệt đối không bịa ra tin tuyển dụng không tồn tại.";

            var prompt = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(contextSummary))
            {
                prompt.AppendLine("[Ngữ cảnh hệ thống hiện tại]");
                prompt.AppendLine(contextSummary);
                prompt.AppendLine();
            }

            if (history.Count > 0)
            {
                prompt.AppendLine("[Lịch sử hội thoại gần đây]");
                foreach (var turn in history.TakeLast(6))
                {
                    string roleLabel = string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                        ? "Trợ lý"
                        : "Người dùng";
                    prompt.AppendLine($"{roleLabel}: {turn.Text}");
                }
                prompt.AppendLine();
            }

            prompt.AppendLine($"Người dùng: {message}");

            return await CallGeminiAsync(systemInstruction, prompt.ToString());
        }

        private async Task<AiResult<string>> CallGeminiAsync(string systemInstruction, string userPrompt)
        {
            if (!IsConfigured)
            {
                return AiResult<string>.Fail(
                    "Chưa cấu hình Gemini API Key. Vui lòng thiết lập Gemini:ApiKey trong User Secrets hoặc appsettings.Development.json.");
            }

            string lastError = "Không thể nhận phản hồi từ Gemini API.";

            for (int i = 0; i < _models.Count; i++)
            {
                string model = _models[i];
                bool hasNext = i < _models.Count - 1;

                var payload = new
                {
                    model,
                    system_instruction = systemInstruction,
                    input = userPrompt,
                    store = false
                };

                using var request = new HttpRequestMessage(HttpMethod.Post, _baseUrl);
                request.Headers.Add("x-goog-api-key", _apiKey);
                request.Headers.Add("Api-Revision", "2026-05-20");
                request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                try
                {
                    using var response = await _http.SendAsync(request);
                    string body = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        int code = (int)response.StatusCode;
                        string detail = ExtractErrorMessage(body);
                        lastError = $"Lỗi gọi Gemini API ({code}): {detail}";

                        if (hasNext && (code == 429 || code == 503))
                        {
                            continue;
                        }

                        return AiResult<string>.Fail(lastError);
                    }

                    string? text = ExtractOutputText(body);
                    if (string.IsNullOrWhiteSpace(text))
                    {
                        return AiResult<string>.Fail("Gemini API không trả về nội dung văn bản.");
                    }

                    return AiResult<string>.Ok(text.Trim());
                }
                catch (TaskCanceledException)
                {
                    return AiResult<string>.Fail("Kết nối tới Gemini API bị quá thời gian chờ. Vui lòng thử lại.");
                }
                catch (HttpRequestException ex)
                {
                    return AiResult<string>.Fail("Không thể kết nối tới Gemini API: " + ex.Message);
                }
            }

            return AiResult<string>.Fail(lastError);
        }

        public static string? ExtractOutputText(string rawJson)
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("output_text", out var directText) && directText.ValueKind == JsonValueKind.String)
            {
                return directText.GetString();
            }

            if (!root.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var sb = new StringBuilder();
            foreach (var step in steps.EnumerateArray())
            {
                if (step.TryGetProperty("type", out var stepType) &&
                    !string.Equals(stepType.GetString(), "model_output", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!step.TryGetProperty("content", out var content))
                {
                    continue;
                }

                if (content.ValueKind == JsonValueKind.Array)
                {
                    foreach (var part in content.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(t.GetString());
                        }
                    }
                }
                else if (content.ValueKind == JsonValueKind.Object &&
                         content.TryGetProperty("parts", out var parts) &&
                         parts.ValueKind == JsonValueKind.Array)
                {
                    foreach (var part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        {
                            sb.Append(t.GetString());
                        }
                    }
                }
            }

            return sb.Length > 0 ? sb.ToString() : null;
        }

        public static T? DeserializeAiJson<T>(string rawText) where T : class
        {
            if (string.IsNullOrWhiteSpace(rawText)) return null;

            string cleaned = rawText.Trim();
            if (cleaned.StartsWith("```"))
            {
                int firstNewLine = cleaned.IndexOf('\n');
                if (firstNewLine >= 0)
                {
                    cleaned = cleaned.Substring(firstNewLine + 1);
                }
                int lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
                if (lastFence >= 0)
                {
                    cleaned = cleaned.Substring(0, lastFence);
                }
                cleaned = cleaned.Trim();
            }

            int start = cleaned.IndexOf('{');
            int end = cleaned.LastIndexOf('}');
            if (start < 0 || end <= start)
            {
                return null;
            }

            string jsonSlice = cleaned.Substring(start, end - start + 1);
            try
            {
                return JsonSerializer.Deserialize<T>(jsonSlice, JsonOptions);
            }
            catch
            {
                return null;
            }
        }

        private static string ExtractErrorMessage(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var err) &&
                    err.TryGetProperty("message", out var msg))
                {
                    return msg.GetString() ?? body;
                }
            }
            catch
            {
                // bỏ qua lỗi parse JSON lỗi
            }

            return body.Length > 200 ? body.Substring(0, 200) + "..." : body;
        }
    }
}
