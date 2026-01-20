using System;
using System.ComponentModel.DataAnnotations;

namespace Infrastructure.InMemory.Data
{
    public class ChatSessionEntity
    {
        [Key]
        public string Id { get; set; } = default!;
        public string Profile { get; set; } = string.Empty;
        public string UserId { get; set; } = default!;
        public string? ChatId { get; set; }
        public string? Title { get; set; }
        public string? LastSummary { get; set; }
        public bool IsPinned { get; set; }
        public bool IsTemporaryChat { get; set; }
        public bool IsActionSession { get; set; }
        public string VersionId { get; set; } = default!;
        public DateTime UpdatedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}