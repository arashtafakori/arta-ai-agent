using System;

namespace Infrastructure.InMemory.Data
{
    public class ConversationTagEntity
    {
        public string Id { get; set; } = default!;
        public string EntityName { get; set; } = default!;
        public string TagType { get; set; } = default!;
        public string TagName { get; set; } = default!;
        public string VersionId { get; set; } = default!;
        public DateTime UpdatedAt { get; set; }
    }
}


