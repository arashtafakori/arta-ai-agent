namespace API.Controllers
{
    public class AiAgentDto
    {
        public string? Id { get; set; }
        public string? Service { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
        public int Order { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateAiAgentRequest
    {
        public string? Service { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
        public int Order { get; set; }
    }

    public class UpdateAiAgentRequest
    {
        public string? Id { get; set; }
        public string? Service { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool? IsEnabled { get; set; }
        public int? Order { get; set; }
    }
    
    public class ChatRequest
    {
        public string AiAgentId { get; set; } = default!;
        public string ModelId { get; set; } = default!;
        public string Prompt { get; set; } = default!;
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
