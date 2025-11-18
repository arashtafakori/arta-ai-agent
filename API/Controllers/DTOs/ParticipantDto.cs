using API.MediaClientService;
using System.Text.Json.Serialization;

namespace API.Controllers
{
    public class ParticipantDto
    {
        public string? Id { get; set; }
        public string? ContentProfileId { get; set; }
        public string? Name { get; set; }
        public int Age { get; set; }
        public bool Sex { get; set; }
        public List<MediaReferenceDto> MediaReferences { get; set; } = new List<MediaReferenceDto>();
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateParticipantRequest
    {
        public string? ContentProfileId { get; set; }
        public string? Name { get; set; }
        public int Age { get; set; }
        public bool Sex { get; set; }
        public string? MediaReferences { get; set; }
    }

    public class UpdateParticipantRequest
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public int? Age { get; set; }
        public bool? Sex { get; set; }
        public string? MediaReferences { get; set; }
    }
}

