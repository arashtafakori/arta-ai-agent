using API.MediaClientService;
using Microsoft.AspNetCore.Mvc;

namespace API.ChronicleClientService
{
    public class ChronicleDraftDto
    {
        public string? Id { get; set; }
        public string? DataJson { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public List<MediaReferenceDto> MediaReferences { get; set; } = new List<MediaReferenceDto>();
    }
}
