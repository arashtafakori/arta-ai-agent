using API.MediaClientService;
using System.Text.Json.Serialization;

namespace API.Controllers
{
    public class CategoryDto
    {
        public string? Id { get; set; }
        public string? ContentProfileId { get; set; }
        public string? CategoryLevelId { get; set; }
        public string? ParentCategoryId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public List<MediaReferenceDto> MediaReferences { get; set; } = new List<MediaReferenceDto>();
        public int Order { get; set; }
		public bool ContentEnabled { get; set; }
		public bool HasSubCategories { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateCategoryRequest
    {
        public string? ContentProfileId { get; set; }
        public string? CategoryLevelId { get; set; }
        public string? ParentCategoryId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? MediaReferences { get; set; }
    }

    public class UpdateCategoryRequest
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? MediaReferences { get; set; }
        public string? ParentCategoryId { get; set; }
    }

    public class UpdateCategoryOrderRequest
    {
        public string? ContentProfileId { get; set; }
        public string? ParentCategoryId { get; set; }
        public List<string> OrderedIds { get; set; } = new List<string>();
    }
}


