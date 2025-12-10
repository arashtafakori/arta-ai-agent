using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Application;
using Artasoft.Utils.Api;
using Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using API.ChronicleClientService;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v1/tags")]
    [Authorize]
    public class ConversationTagController : ControllerBase
    {
        private readonly ConversationTagService _service;
        private readonly IChronicleClient _chronicleClient;

        public ConversationTagController(ConversationTagService service, IChronicleClient chronicleClient)
        {
            _service = service;
            _chronicleClient = chronicleClient;
        }

        [HttpGet]
        public ActionResult<ApiResponse<List<ConversationTagDto>>> GetAll(
            [FromQuery] string entityName,
            [FromQuery] string tagType,
            [FromQuery] string? query = null,
            [FromQuery] int? limit = null)
        {
            if (string.IsNullOrWhiteSpace(entityName) || string.IsNullOrWhiteSpace(tagType))
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Error = new ApiError { Message = "entityName and tagType are required." }
                });
            }

            IEnumerable<ConversationTag> entities;
            if (string.IsNullOrWhiteSpace(query))
            {
                entities = _service.List(entityName, tagType);
            }
            else
            {
                entities = _service.Search(entityName, tagType, query!, limit);
            }

            var list = entities.ToList();
            var items = list
                .Select(t => new ConversationTagDto
                {
                    Id = t.Id,
                    EntityName = t.EntityName,
                    TagType = t.TagType,
                    TagName = t.TagName,
                    VersionId = t.VersionId,
                    UpdatedAt = t.UpdatedAt
                })
                .ToList();

            // Weak ETag for caching
            var etag = ComputeAggregateETag(list.Select(t => $"{t.Id}:{t.VersionId}").OrderBy(s => s));
            var lastModified = list.Any() ? list.Max(t => t.UpdatedAt) : (DateTime?)null;

            var typedReqHeaders = Request.GetTypedHeaders();
            var currentTag = new EntityTagHeaderValue(
                new Microsoft.Extensions.Primitives.StringSegment(etag.TrimStart('W', '/')),
                isWeak: true);

            if (typedReqHeaders.IfNoneMatch != null &&
                typedReqHeaders.IfNoneMatch.Any(match => match.Tag == currentTag.Tag))
            {
                var h = Response.GetTypedHeaders();
                h.ETag = currentTag;
                if (lastModified.HasValue) h.LastModified = lastModified.Value.ToUniversalTime();
                return StatusCode(StatusCodes.Status304NotModified);
            }

            {
                var h = Response.GetTypedHeaders();
                h.ETag = currentTag;
                if (lastModified.HasValue) h.LastModified = lastModified.Value.ToUniversalTime();
            }

            return Ok(new ApiResponse<List<ConversationTagDto>> { Success = true, Data = items });
        }

        [HttpPost]
        public ActionResult<ApiResponse<ConversationTagDto>> Create([FromBody] CreateConversationTagRequest req)
        {
            var e = _service.Create(req.EntityName!, req.TagType!, req.TagName!);
            var dto = new ConversationTagDto
            {
                Id = e.Id,
                EntityName = e.EntityName,
                TagType = e.TagType,
                TagName = e.TagName,
                VersionId = e.VersionId,
                UpdatedAt = e.UpdatedAt
            };

            return CreatedAtAction(nameof(GetAll), new ApiResponse<ConversationTagDto> { Success = true, Data = dto });
        }

        [HttpPut]
        public ActionResult<ApiResponse<ConversationTagDto>> Update([FromBody] UpdateConversationTagRequest req)
        {
            var e = _service.Update(req.Id!, req.TagName!);
            var dto = new ConversationTagDto
            {
                Id = e.Id,
                EntityName = e.EntityName,
                TagType = e.TagType,
                TagName = e.TagName,
                VersionId = e.VersionId,
                UpdatedAt = e.UpdatedAt
            };

            return Ok(new ApiResponse<ConversationTagDto> { Success = true, Data = dto });
        }

        [HttpDelete("{id}")]
        public ActionResult<ApiResponse<object>> Delete(string id)
        {
            _service.Delete(id);
            return Ok(new ApiResponse<object> { Success = true });
        }

        [HttpGet("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<List<ChronicleDraftDto>>>> ListDrafts(string id)
        {
            // Simple existence check
            // We do not need full profile here; a missing history is acceptable as 404
            var drafts = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.ConversationTag, id);
            var ordered = drafts.Where(d => d.IsDraft).OrderByDescending(d => d.CreatedAt).ToList();

            var results = ordered.Select(d => new ChronicleDraftDto
            {
                Id = d.Id,
                DataJson = d.DataJson,
                CreatedAt = d.CreatedAt,
                CreatedBy = d.CreatedBy,
                MediaReferences = new List<API.MediaClientService.MediaReferenceDto>()
            }).ToList();

            return Ok(new ApiResponse<List<ChronicleDraftDto>> { Success = true, Data = results });
        }

        [HttpDelete("{id}/drafts/{draftId}")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDraft(string id, string draftId)
        {
            _ = await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok(new ApiResponse<object> { Success = true });
        }

        [HttpDelete("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDrafts(string id)
        {
            _ = await _chronicleClient.DeleteDraftsAsync(DomainObjectsNames.ConversationTag, id);
            return Ok(new ApiResponse<object> { Success = true });
        }

        private static string ComputeAggregateETag(IEnumerable<string> parts)
        {
            var joined = string.Join("|", parts);
            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(joined);
            var hash = sha.ComputeHash(bytes);
            var base64 = Convert.ToBase64String(hash);
            return $"\"{base64}\"";
        }
    }

    public class ConversationTagDto
    {
        public string? Id { get; set; }
        public string? EntityName { get; set; }
        public string? TagType { get; set; }
        public string? TagName { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateConversationTagRequest
    {
        public string? EntityName { get; set; }
        public string? TagType { get; set; }
        public string? TagName { get; set; }
    }

    public class UpdateConversationTagRequest
    {
        public string? Id { get; set; }
        public string? TagName { get; set; }
    }
}


