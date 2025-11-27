using System;

namespace Infrastructure.InMemory.Data
{
    public class AiAgentEntity
    {
        public string Id { get; set; } = default!;
        public string Service { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
        public int Order { get; set; }
        public string VersionId { get; set; } = default!;
        public DateTime UpdatedAt { get; set; }
    }
}


