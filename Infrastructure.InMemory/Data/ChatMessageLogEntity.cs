using System;

namespace Infrastructure.InMemory.Data
{
    public class ChatMessageLogEntity
    {
        public string Id { get; set; } = default!;
        public string Profile { get; set; } = string.Empty;
        public string ChatSessionId { get; set; } = default!;
        public string? MessageId { get; set; }
        public string? UserId { get; set; }

        public string ProviderId { get; set; } = default!;
        public string ProviderName { get; set; } = default!;
        public string ModelId { get; set; } = default!;
        public string ModelName { get; set; } = default!;
        public string ModelVersion { get; set; } = default!;

        public string? SystemMessage { get; set; }
        public string? ChatOptionMarkdown { get; set; }
        public string? ConversationProfileMarkdown { get; set; }
        public string? UserMessage { get; set; }

        public string MessageType { get; set; } = default!; // Request or Response
        public string? ParentLogId { get; set; }
        public string? ChatMessageLogRefId { get; set; }

        public bool IsSuccessful { get; set; }
        public string? ResultContent { get; set; }
        public string? ErrorMessage { get; set; }

        public int? InputTokens { get; set; }
        public int? OutputTokens { get; set; }
        public int? TotalTokens { get; set; }
        public long ExecutionDurationMs { get; set; }

        public DateTime CreatedAt { get; set; }
        public string? RawBodyResponse { get; set; }
        public string? RawBodyRequest { get; set; }
    }
}

