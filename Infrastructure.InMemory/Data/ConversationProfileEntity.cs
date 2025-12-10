using System;

namespace Infrastructure.InMemory.Data
{
    public class ConversationProfileEntity
    {
        public string Id { get; set; } = default!;
        public string Title { get; set; } = default!;
        public int ProfileVersion { get; set; }
        public bool IsEnabled { get; set; }
        public string UserId { get; set; } = default!;
        public string PayloadJson { get; set; } = "{}";
        public string VersionId { get; set; } = default!;
        public DateTime UpdatedAt { get; set; }
    }
}


