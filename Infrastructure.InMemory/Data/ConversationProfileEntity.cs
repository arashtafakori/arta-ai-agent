using System;

namespace Infrastructure.InMemory.Data
{
    public class ConversationProfileEntity
    {
        public string Id { get; set; } = default!;
        public string Profile { get; set; } = string.Empty;
        public string UserId { get; set; } = default!;
        public string Name { get; set; } = default!;
        public bool Enabled { get; set; } = true;
        public string Description { get; set; } = string.Empty;
        public string PayloadJson { get; set; } = "{}";
        public DateTime UpdatedAt { get; set; }
    }
}

