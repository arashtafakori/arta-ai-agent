using System;

namespace Application
{
    public class ChronicleDto
    {
        public string? Id { get; set; }
        public string? DomainName { get; set; }
        public string? EntityId { get; set; }
        public string? DataJson { get; set; }
        public bool IsDraft { get; set; }
        public int? Version { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
    }
}


