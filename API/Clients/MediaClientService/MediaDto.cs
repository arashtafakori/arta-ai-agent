using Microsoft.AspNetCore.Mvc;

namespace API.MediaClientService
{
    public class MediaReferenceDto
    {
        public string? TagName { get; set; }
        public MediaDtoLite Media { get; set; } = default!;
    }

    public class MediaDtoLite
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public List<MediaFileDto> MediaFiles { get; set; } = new List<MediaFileDto>();
        public List<MediaReferenceDto> MediaReferences { get; set; } = new List<MediaReferenceDto>();
    }

    public class MediaFileDto
    {
        public string? TagName { get; set; }
        public string? Url { get; set; }
    }

    public class MediaServerDto
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public List<MediaFileDto>? MediaFiles { get; set; }
        public List<MediaReferenceDto>? MediaReferences { get; set; }
    }

    public class MediaTagServerDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public bool? IsProtected { get; set; }
    }
}
