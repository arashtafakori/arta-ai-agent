using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Application;
using Artasoft.Utils.Api;
using Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.ChronicleClientService;

namespace API.Controllers
{
    [ApiController]
    [Route("api/v1/conversation-profiles")]
    [Authorize]
    public class ConversationProfileController : ControllerBase
    {
        private readonly ConversationProfileService _service;
        private readonly IChronicleClient _chronicleClient;
        private readonly ICurrentUserService _currentUser;

        public ConversationProfileController(
            ConversationProfileService service,
            IChronicleClient chronicleClient,
            ICurrentUserService currentUser)
        {
            _service = service;
            _chronicleClient = chronicleClient;
            _currentUser = currentUser;
        }

        [HttpGet]
        public ActionResult<ApiResponse<List<object>>> Get()
        {
            var items = _service.ListRaw()
                .Select(p =>
                {
                    var payloadJson = _service.GetPayloadWithNames(p);
                    var root = JsonNode.Parse(payloadJson) as JsonObject ?? new JsonObject();

                    var dto = new JsonObject
                    {
                        ["id"] = p.Id,
                        ["title"] = p.Title,
                        ["profileVersion"] = p.ProfileVersion,
                        ["isEnabled"] = p.IsEnabled,
                        ["userId"] = p.UserId,
                        ["versionId"] = p.VersionId,
                        ["updatedAt"] = p.UpdatedAt
                    };

                    foreach (var kv in root)
                    {
                        // Clone node before attaching to avoid \"node already has a parent\" errors
                        dto[kv.Key] = kv.Value?.DeepClone();
                    }

                    return (object)dto;
                })
                .ToList();

            return Ok(new ApiResponse<List<object>> { Success = true, Data = items });
        }

        [HttpGet("{id}")]
        public ActionResult<ApiResponse<object>> GetById(string id)
        {
            var profile = _service.GetById(id, throwIfNotFound: true);
            var payloadJson = _service.GetPayloadWithNames(profile);
            var root = JsonNode.Parse(payloadJson) as JsonObject ?? new JsonObject();

            var dto = new JsonObject
            {
                ["id"] = profile.Id,
                ["title"] = profile.Title,
                ["profileVersion"] = profile.ProfileVersion,
                ["isEnabled"] = profile.IsEnabled,
                ["userId"] = profile.UserId,
                ["versionId"] = profile.VersionId,
                ["updatedAt"] = profile.UpdatedAt
            };

            foreach (var kv in root)
            {
                dto[kv.Key] = kv.Value?.DeepClone();
            }

            return Ok(new ApiResponse<object> { Success = true, Data = dto });
        }

        [HttpPost]
        public ActionResult<ApiResponse<object>> CreateBase([FromBody] CreateConversationProfileRequest req)
        {
            var userId = string.IsNullOrWhiteSpace(req.UserId) ? _currentUser.UserId ?? string.Empty : req.UserId!;
            var profile = _service.CreateBase(req.Title!, userId, req.ProfileVersion);

            var dto = new
            {
                id = profile.Id,
                title = profile.Title,
                profileVersion = profile.ProfileVersion,
                isEnabled = profile.IsEnabled,
                userId = profile.UserId,
                versionId = profile.VersionId,
                updatedAt = profile.UpdatedAt
            };

            return CreatedAtAction(nameof(GetById), new { id = profile.Id }, new ApiResponse<object> { Success = true, Data = dto });
        }

        [HttpPut("{id}")]
        public ActionResult<ApiResponse<object>> UpdateBase(string id, [FromBody] UpdateConversationProfileRequest req)
        {
            var profile = _service.UpdateBase(
                id,
                req.Title,
                req.IsEnabled,
                req.ProfileVersion,
                req.UserId);

            var dto = new
            {
                id = profile.Id,
                title = profile.Title,
                profileVersion = profile.ProfileVersion,
                isEnabled = profile.IsEnabled,
                userId = profile.UserId,
                versionId = profile.VersionId,
                updatedAt = profile.UpdatedAt
            };

            return Ok(new ApiResponse<object> { Success = true, Data = dto });
        }

        [HttpPut("{id}/identity")]
        public ActionResult<ApiResponse<object>> UpdateIdentity(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "identity", "Conversation profile identity updated");
        }

        [HttpPut("{id}/localization")]
        public ActionResult<ApiResponse<object>> UpdateLocalization(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "localization", "Conversation profile localization updated");
        }

        [HttpPut("{id}/communication")]
        public ActionResult<ApiResponse<object>> UpdateCommunication(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "communication", "Conversation profile communication updated");
        }

        [HttpPut("{id}/domain-preferences")]
        public ActionResult<ApiResponse<object>> UpdateDomainPreferences(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "domainPreferences", "Conversation profile domain preferences updated");
        }

        [HttpPut("{id}/output-formatting")]
        public ActionResult<ApiResponse<object>> UpdateOutputFormatting(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "outputFormatting", "Conversation profile output formatting updated");
        }

        [HttpPut("{id}/interaction-style")]
        public ActionResult<ApiResponse<object>> UpdateInteractionStyle(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "interactionStyle", "Conversation profile interaction style updated");
        }

        [HttpPut("{id}/constraints")]
        public ActionResult<ApiResponse<object>> UpdateConstraints(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "constraints", "Conversation profile constraints updated");
        }

        [HttpPut("{id}/summarization")]
        public ActionResult<ApiResponse<object>> UpdateSummarization(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "summarization", "Conversation profile summarization updated");
        }

        [HttpPut("{id}/memory")]
        public ActionResult<ApiResponse<object>> UpdateMemory(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "memory", "Conversation profile memory updated");
        }

        [HttpPut("{id}/conversation-defaults")]
        public ActionResult<ApiResponse<object>> UpdateConversationDefaults(string id, [FromBody] JsonObject body)
        {
            return UpdateSection(id, body, "conversationDefaults", "Conversation profile conversation defaults updated");
        }

        private ActionResult<ApiResponse<object>> UpdateSection(string id, JsonObject body, string sectionName, string actionMessage)
        {
            var profile = _service.GetById(id, throwIfNotFound: true);
            var payloadJson = _service.GetPayloadWithNames(profile);
            var root = JsonNode.Parse(payloadJson) as JsonObject ?? new JsonObject();

            JsonNode? newSection;

            if (body.ContainsKey(sectionName))
            {
                newSection = body[sectionName];
            }
            else
            {
                // Assume the body itself is the section object
                newSection = body;
            }

            // Clone node before attaching to a different tree
            root[sectionName] = newSection?.DeepClone();

            var updated = _service.UpdateFromNamesPayload(id, root.ToJsonString(), actionMessage);
            var updatedPayloadJson = _service.GetPayloadWithNames(updated);
            var updatedRoot = JsonNode.Parse(updatedPayloadJson) as JsonObject ?? new JsonObject();

            var dto = new JsonObject
            {
                ["id"] = updated.Id,
                ["title"] = updated.Title,
                ["profileVersion"] = updated.ProfileVersion,
                ["isEnabled"] = updated.IsEnabled,
                ["userId"] = updated.UserId,
                ["versionId"] = updated.VersionId,
                ["updatedAt"] = updated.UpdatedAt
            };

            foreach (var kv in updatedRoot)
            {
                dto[kv.Key] = kv.Value?.DeepClone();
            }

            return Ok(new ApiResponse<object> { Success = true, Data = dto });
        }

        [HttpPost("from-json")]
        public ActionResult<ApiResponse<object>> CreateFromJson([FromBody] JsonObject body)
        {
            var jsonContent = body.ToJsonString();
            var userId = _currentUser.UserId ?? string.Empty;
            var profile = _service.CreateFromNamesJson(jsonContent, userId);

            var payloadJson = _service.GetPayloadWithNames(profile);
            var root = JsonNode.Parse(payloadJson) as JsonObject ?? new JsonObject();

            var dto = new JsonObject
            {
                ["id"] = profile.Id,
                ["title"] = profile.Title,
                ["profileVersion"] = profile.ProfileVersion,
                ["isEnabled"] = profile.IsEnabled,
                ["userId"] = profile.UserId,
                ["versionId"] = profile.VersionId,
                ["updatedAt"] = profile.UpdatedAt
            };

            foreach (var kv in root)
            {
                dto[kv.Key] = kv.Value?.DeepClone();
            }

            return CreatedAtAction(nameof(GetById), new { id = profile.Id }, new ApiResponse<object> { Success = true, Data = dto });
        }

        [HttpGet("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<List<ChronicleDraftDto>>>> ListDrafts(string id)
        {
            _ = _service.GetById(id, throwIfNotFound: true);
            var drafts = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.ConversationProfile, id);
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
            _ = _service.GetById(id, throwIfNotFound: true);
            _ = await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok(new ApiResponse<object> { Success = true });
        }

        [HttpDelete("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDrafts(string id)
        {
            _ = _service.GetById(id, throwIfNotFound: true);
            _ = await _chronicleClient.DeleteDraftsAsync(DomainObjectsNames.ConversationProfile, id);
            return Ok(new ApiResponse<object> { Success = true });
        }
    }

    public class CreateConversationProfileRequest
    {
        public string? Title { get; set; }
        public int? ProfileVersion { get; set; }
        public string? UserId { get; set; }
    }

    public class UpdateConversationProfileRequest
    {
        public string? Title { get; set; }
        public int? ProfileVersion { get; set; }
        public bool? IsEnabled { get; set; }
        public string? UserId { get; set; }
    }
}


