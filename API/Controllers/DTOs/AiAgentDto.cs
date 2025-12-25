namespace API.Controllers
{
    public class AiProviderDto
    {
        public string? Id { get; set; }
        public string? Provider { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
        public int Order { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateAiProviderRequest
    {
        public string? Provider { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
        public int Order { get; set; }
    }

    public class UpdateAiProviderRequest
    {
        public string? Id { get; set; }
        public string? Provider { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool? IsEnabled { get; set; }
        public int? Order { get; set; }
    }
    
    public class ChatRequest
    {
        public string? ChatSessionId { get; set; }
        public string? MessageId { get; set; }
        public string AiProviderId { get; set; } = default!;
        public string ModelId { get; set; } = default!;
        public string Prompt { get; set; } = default!;
        public string? ChatOptionId { get; set; }
        public string? ConversationProfileId { get; set; }
        public List<ContextMessage>? ContextMessages { get; set; }
        public string? ChatSummary { get; set; }
    }

    public class ContextMessage
    {
        public string? Role { get; set; }
        public string? Content { get; set; }
        public string? Message { get; set; } // Fallback for different naming conventions
        public string? Type { get; set; }    // Fallback for different naming conventions
    }

    public class ChatOptionsDto
    {
        public BasicOptions Basic { get; set; } = new();
        public ContextManagementOptions ContextManagement { get; set; } = new();
        public SummaryManagementOptions SummaryManagement { get; set; } = new();
        public MemoryManagementOptions MemoryManagement { get; set; } = new();
        public PromptEnhancementOptions PromptEnhancement { get; set; } = new();
    }

    public class BasicOptions
    {
        public int ContextMessageCount { get; set; } = 10;
        public bool IncludeSummary { get; set; }
        public double Temperature { get; set; } = 0.7;
        public int MaxResponseTokens { get; set; } = 1000;
    }

    public class ContextManagementOptions
    {
        public bool IncludeLatestMessages { get; set; } = true;
        public int MaxMessagesToInclude { get; set; } = 10;
        public List<string> IncludeMessageTypes { get; set; } = new() { "user", "assistant" };
        public bool ExcludeSystemMessages { get; set; } = true;
        public bool TruncateLongMessages { get; set; } = true;
        public int MaxMessageLength { get; set; } = 1000;
    }

    public class SummaryManagementOptions
    {
        public bool Enabled { get; set; }
    }

    public class MemoryManagementOptions
    {
        public bool Enabled { get; set; }
    }

    public class PromptEnhancementOptions
    {
        public bool Enabled { get; set; }
    }

    public class ChatResponse
    {
        public string Content { get; set; } = default!;
        public ChatResponseType Type { get; set; }
        public List<string>? ImageUrls { get; set; }
        public List<string>? AudioUrls { get; set; }
        public string? ErrorMessage { get; set; }
        public int? InputTokens { get; set; }
        public int? OutputTokens { get; set; }
        public int? TotalTokens { get; set; }
        public string? LogId { get; set; }
        public string? RawResponse { get; set; }
        public string? RawRequest { get; set; }
    }

    public enum ChatResponseType
    {
        Text,
        Image,
        Audio
    }
}
