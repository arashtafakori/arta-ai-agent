using System.Collections.Generic;

namespace Application.Chat
{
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


