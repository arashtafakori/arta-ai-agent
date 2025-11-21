namespace API.Controllers
{
    public class AiAgentDto
    {
        public string? Id { get; set; }
        public string? Type { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateAiAgentRequest
    {
        public string? Type { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool IsEnabled { get; set; }
    }

    public class UpdateAiAgentRequest
    {
        public string? Id { get; set; }
        public string? Type { get; set; }
        public string? Name { get; set; }
        public string? Configuration { get; set; }
        public bool? IsEnabled { get; set; }
    }
}
