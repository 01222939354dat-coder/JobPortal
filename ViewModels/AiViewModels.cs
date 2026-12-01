namespace JobPortal.ViewModels
{
    public class AiResult<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? Error { get; set; }

        public static AiResult<T> Ok(T data) => new() { Success = true, Data = data };
        public static AiResult<T> Fail(string error) => new() { Success = false, Error = error };
    }

    public class AiCvAssistRequest
    {
        public string Mode { get; set; } = "full"; // "full" hoặc "improve"
        public string? JobPosition { get; set; }
        public string? BackgroundNotes { get; set; }
        public string? Summary { get; set; }
        public string? Skills { get; set; }
        public string? Education { get; set; }
        public string? Experience { get; set; }
        public string? Projects { get; set; }
        public string? Certifications { get; set; }
        public string? Languages { get; set; }
    }

    public class CvDraftSuggestion
    {
        public string Summary { get; set; } = string.Empty;
        public string Skills { get; set; } = string.Empty;
        public string Education { get; set; } = string.Empty;
        public string Experience { get; set; } = string.Empty;
        public string Projects { get; set; } = string.Empty;
        public string Certifications { get; set; } = string.Empty;
        public string Languages { get; set; } = string.Empty;
    }

    public class JobMatchRequest
    {
        public int JobId { get; set; }
        public int CvId { get; set; }
    }

    public class EmployerEvaluateRequest
    {
        public int ApplicationId { get; set; }
    }

    public class JobMatchResult
    {
        public int Score { get; set; }
        public string Summary { get; set; } = string.Empty;
        public List<string> MatchedSkills { get; set; } = new();
        public List<string> MissingSkills { get; set; } = new();
        public List<string> Suggestions { get; set; } = new();
    }

    public class AiJdRequest
    {
        public string Title { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public string? LocationName { get; set; }
        public string? SalaryText { get; set; }
        public string? Notes { get; set; }
    }

    public class JdSuggestion
    {
        public string Description { get; set; } = string.Empty;
        public string Requirements { get; set; } = string.Empty;
    }

    public class ChatTurn
    {
        public string Role { get; set; } = "user"; // "user" | "assistant"
        public string Text { get; set; } = string.Empty;
    }

    public class AiChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<ChatTurn> History { get; set; } = new();
    }
}
