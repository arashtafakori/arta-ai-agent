using API.MediaClientService;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

namespace API.Controllers
{
    public class ContentProfileDto
    {
        public string? Id { get; set; }
        public string? BaseLanguageId { get; set; }
        public string? LearningLanguageId { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public LanguageInfoDto? BaseLanguage { get; set; }
        public LanguageInfoDto? LearningLanguage { get; set; }
    }

    public class CreateContentProfileRequest
    {
        public string? BaseLanguageId { get; set; }
        public string? LearningLanguageId { get; set; }
    }

    public class UpdateContentProfileRequest
    {
        public string? Id { get; set; }
        public string? BaseLanguageId { get; set; }
        public string? LearningLanguageId { get; set; }
    }

    public class LanguageInfoDto
    {
        public string? Id { get; set; }
        public string? Exonym { get; set; }
        public string? Endonym { get; set; }
        public string? Code { get; set; }
        public List<MediaReferenceDto> MediaReferences { get; set; } = new List<MediaReferenceDto>();
    }
}
