using System;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.InMemory.Data
{
    public class ChatMessageEntity
    {
        [Key]
        public string Id { get; set; } = default!;
        public string Profile { get; set; } = string.Empty;
        public string UserId { get; set; } = default!;
        public string ChatSessionId { get; set; } = default!;
        public string Sender { get; set; } = default!; // "User" or "AI"
        public string Content { get; set; } = default!;
        public DateTime SentAt { get; set; }
        public bool IsError { get; set; }
        public string? ErrorDetails { get; set; }
        public string? LogId { get; set; }
        public string VersionId { get; set; } = default!;
        public DateTime UpdatedAt { get; set; }
    }
}