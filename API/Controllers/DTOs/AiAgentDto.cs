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
        public string AiProviderId { get; set; } = default!;
        public string ModelId { get; set; } = default!;
        public string Prompt { get; set; } = default!;
        public object? ChatOptions { get; set; }
        public object? ConversationProfile { get; set; }
        public List<object>? ContextMessages { get; set; }
        public string? ChatSummary { get; set; }
    }

    public class ChatResponse
    {
        public string Content { get; set; } = default!;
        public ChatResponseType Type { get; set; }
        public List<string>? ImageUrls { get; set; }
        public List<string>? AudioUrls { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public enum ChatResponseType
    {
        Text,
        Image,
        Audio
    }
}
