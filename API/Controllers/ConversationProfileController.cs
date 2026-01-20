using System;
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
                .Select(p => MapToDto(p))
                .ToList();

            return Ok(new ApiResponse<List<object>> { Success = true, Data = items });
        }

        [HttpGet("{id}")]
        public ActionResult<ApiResponse<object>> GetById(string id)
        {
            var profile = _service.GetById(id, throwIfNotFound: true);
            return Ok(new ApiResponse<object> { Success = true, Data = MapToDto(profile) });
        }

        [HttpPost("from-json")]
        public ActionResult<ApiResponse<object>> CreateFromJson([FromBody] object body)
        {
            var jsonContent = System.Text.Json.JsonSerializer.Serialize(body);
            var userId = _currentUser.UserId ?? "test-user";

            var profile = _service.CreateFromJson(jsonContent, userId);

            return CreatedAtAction(nameof(GetById), new { id = profile.Id }, new ApiResponse<object> { Success = true, Data = MapToDto(profile) });
        }

        [HttpPost]
        public ActionResult<ApiResponse<object>> CreateBase([FromBody] CreateConversationProfileRequest req)
        {
            var userId = string.IsNullOrWhiteSpace(req.UserId) ? _currentUser.UserId ?? "test-user" : req.UserId!;
            var profile = _service.CreateBase(userId, req.Name, req.Description);

            return CreatedAtAction(nameof(GetById), new { id = profile.Id }, new ApiResponse<object> { Success = true, Data = MapToDto(profile) });
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateContent(string id, [FromBody] object body)
        {
            // Serialize the object to JSON string
            var jsonContent = System.Text.Json.JsonSerializer.Serialize(body);
            var updated = await _service.UpdatePayload(id, jsonContent, "Conversation profile content updated");
            return Ok(new ApiResponse<object> { Success = true, Data = MapToDto(updated) });
        }

        // We should support UpdateBase too if old clients or UI parts use it, 
        // but now it just updates the JSON behind the scenes.
        // The endpoint signature was UpdateBase(string id, [FromBody] UpdateConversationProfileRequest req)
        // Note: The previous turn removed "UpdateBase" endpoint mapping and replaced PUT {id} with UpdateContent.
        // Wait, the previous turn had:
        // [HttpPut("{id}")] public ActionResult ... UpdateContent
        // And removed UpdateBase endpoint (since PUT {id} was UpdateBase before).
        // So UpdateBase is effectively gone from API surface for PUT {id}, replaced by UpdateContent.
        // However, CreateBase (POST /) is still there.

        [HttpPost("{id}/duplicate")]
        public ActionResult<ApiResponse<object>> Duplicate(string id)
        {
            var original = _service.GetById(id, throwIfNotFound: true);
            var payload = original.PayloadJson;
            var userId = _currentUser.UserId ?? original.UserId;

            // Create new name with random suffix
            var random = new System.Random().Next(1000, 9999);
            var newName = $"{original.Name} - {random}";

            // Create JSON with the new name
            var root = JsonNode.Parse(payload) as JsonObject ?? new JsonObject();
            var jsonToSend = new JsonObject();
            
            // Copy all fields from root
            foreach (var kv in root)
            {
                jsonToSend[kv.Key] = kv.Value?.DeepClone();
            }
            
            // Add name and enabled at root level
            jsonToSend["name"] = newName;
            jsonToSend["enabled"] = original.Enabled;

            var profile = _service.CreateFromJson(jsonToSend.ToJsonString(), userId);
            return CreatedAtAction(nameof(GetById), new { id = profile.Id }, new ApiResponse<object> { Success = true, Data = MapToDto(profile) });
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

        [HttpGet("{id}/history")]
        public async Task<ActionResult<ApiResponse<List<ChronicleHistoryDto>>>> GetHistory(string id)
        {
            _ = _service.GetById(id, throwIfNotFound: true);
            var versions = await _chronicleClient.ListVersionsAsync(DomainObjectsNames.ConversationProfile, id);
            var ordered = versions.Where(d => !d.IsDraft).OrderByDescending(d => d.Version).ToList();

            var results = ordered.Select(d => new ChronicleHistoryDto
            {
                Id = d.Id,
                DataJson = d.DataJson,
                CreatedAt = d.CreatedAt,
                CreatedBy = d.CreatedBy,
                Version = d.Version ?? 0,
                Action = ExtractActionFromDataJson(d.DataJson)
            }).ToList();

            return Ok(new ApiResponse<List<ChronicleHistoryDto>> { Success = true, Data = results });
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

        [HttpDelete("{id}")]
        public ActionResult<ApiResponse<object>> Delete(string id)
        {
            _service.Delete(id);
            return Ok(new ApiResponse<object> { Success = true });
        }

        [HttpGet("{id}/preview")]
        public ActionResult<ApiResponse<object>> GetPreview(string id)
        {
            var profile = _service.GetById(id, throwIfNotFound: true);
            var previewData = _service.GetPreviewData(profile);
            return Ok(new ApiResponse<object> { Success = true, Data = previewData });
        }

        private object MapToDto(ConversationProfile p)
        {
            JsonObject root;
            try
            {
                root = JsonNode.Parse(p.PayloadJson) as JsonObject ?? new JsonObject();
            }
            catch
            {
                root = new JsonObject();
            }
            
            // Extract meta fields from JSON or defaults

            var dto = new JsonObject
            {
                ["id"] = p.Id,
                ["userId"] = p.UserId,
                ["name"] = p.Name,
                ["enabled"] = p.Enabled,
                ["description"] = p.Description,
                ["updatedAt"] = p.UpdatedAt
            };

            foreach (var kv in root)
            {
                // Skip id, userId, updatedAt, name, enabled, description fields from payload JSON
                // These should only come from the ConversationProfile entity metadata
                if (kv.Key == "id" || kv.Key == "userId" || kv.Key == "updatedAt" || kv.Key == "name" || kv.Key == "enabled" || kv.Key == "description")
                {
                    continue;
                }
                
                dto[kv.Key] = kv.Value?.DeepClone();
            }


            return dto;
        }

        private static string? ExtractActionFromDataJson(string? dataJson)
        {
            if (string.IsNullOrWhiteSpace(dataJson))
                return null;

            try
            {
                var json = System.Text.Json.JsonDocument.Parse(dataJson);
                if (json.RootElement.TryGetProperty("action", out var actionProp) && actionProp.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    return actionProp.GetString();
                }
            }
            catch
            {
                // Ignore parsing errors
            }

            return null;
        }
    }

    public class CreateConversationProfileRequest
    {
        public string? UserId { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
    }

    public class ChronicleHistoryDto
    {
        public string? Id { get; set; }
        public string? DataJson { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedBy { get; set; }
        public int Version { get; set; }
        public string? Action { get; set; }
    }
}