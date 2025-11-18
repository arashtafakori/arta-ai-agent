using System.Text.Json.Serialization;

namespace API.Controllers
{
    public class CategoryLevelDto
    {
			public string? ContentProfileId { get; set; }
			public bool ContentEnabled { get; set; }
        public string? Id { get; set; }
        public string? Name { get; set; }
        public int LevelNumber { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateCategoryLevelRequest
    {
			public string? ContentProfileId { get; set; }
			public bool? ContentEnabled { get; set; }
        public string? Name { get; set; }
    }

    public class UpdateCategoryLevelRequest
    {
        public string? Id { get; set; }
			public bool? ContentEnabled { get; set; }
        public string? Name { get; set; }
    }
}


