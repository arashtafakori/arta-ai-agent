using System;

namespace Infrastructure.PostgreSQL.Data
{
    public class AiAgentEntity
    {
        public string Id { get; set; } = default!;
        public string Name { get; set; } = default!;
        public string? ApiKey { get; set; }
        public bool IsEnabled { get; set; }
        public string VersionId { get; set; } = default!;
        public DateTime UpdatedAt { get; set; }
    }
}


