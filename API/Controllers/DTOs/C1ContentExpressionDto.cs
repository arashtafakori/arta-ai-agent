using API.MediaClientService;
using System;
using System.Collections.Generic;

namespace API.Controllers
{
    public class C1ContentExpressionDto
    {
        public string? Id { get; set; }
        public string? C1ContentId { get; set; }
        public string? CategoryId { get; set; }
        public string? ParticipantId { get; set; }
        public string? PreNote { get; set; }
        public string? BaseExpression { get; set; }
        public string? LearningExpression { get; set; }
        public string? PostNote { get; set; }
        public List<MediaReferenceDto> MediaReferences { get; set; } = new List<MediaReferenceDto>();
        public int Order { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateC1ContentExpressionRequest
    {
        public string? CategoryId { get; set; }
        public string? ParticipantId { get; set; }
        public string? PreNote { get; set; }
        public string? BaseExpression { get; set; }
        public string? LearningExpression { get; set; }
        public string? PostNote { get; set; }
        public string? MediaReferences { get; set; }
    }

    public class UpdateC1ContentExpressionRequest
    {
        public string? Id { get; set; }
        public string? ParticipantId { get; set; }
        public string? PreNote { get; set; }
        public string? BaseExpression { get; set; }
        public string? LearningExpression { get; set; }
        public string? PostNote { get; set; }
        public string? MediaReferences { get; set; }
    }

    public class UpdateC1ContentExpressionOrderRequest
    {
        public string? CategoryId { get; set; }
        public List<string> OrderedIds { get; set; } = new List<string>();
    }
}


