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
    [Route("api/v1/chat-options")]
    [Authorize]
    public class ChatOptionController : ControllerBase
    {
        private readonly ChatOptionService _service;
        private readonly IChronicleClient _chronicleClient;
        private readonly ICurrentUserService _currentUser;

        public ChatOptionController(
            ChatOptionService service,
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
            var chatOption = _service.GetById(id, throwIfNotFound: true);
            return Ok(new ApiResponse<object> { Success = true, Data = MapToDto(chatOption) });
        }

        [HttpPost("from-json")]
        public ActionResult<ApiResponse<object>> CreateFromJson([FromBody] object body)
        {
            var jsonContent = System.Text.Json.JsonSerializer.Serialize(body);
            var userId = _currentUser.UserId ?? "test-user";

            var chatOption = _service.CreateFromJson(jsonContent, userId);

            return CreatedAtAction(nameof(GetById), new { id = chatOption.Id }, new ApiResponse<object> { Success = true, Data = MapToDto(chatOption) });
        }

        [HttpPost]
        public ActionResult<ApiResponse<object>> CreateBase([FromBody] CreateChatOptionRequest req)
        {
            var userId = string.IsNullOrWhiteSpace(req.UserId) ? _currentUser.UserId ?? "test-user" : req.UserId!;
            var chatOption = _service.CreateBase(userId, req.Name ?? string.Empty, req.Enabled ?? true, req.Protected ?? false, req.Description);

            return CreatedAtAction(nameof(GetById), new { id = chatOption.Id }, new ApiResponse<object> { Success = true, Data = MapToDto(chatOption) });
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ApiResponse<object>>> UpdateContent(string id, [FromBody] object body)
        {
            var jsonContent = System.Text.Json.JsonSerializer.Serialize(body);
            var updated = await _service.UpdatePayload(id, jsonContent, "Chat option content updated");
            return Ok(new ApiResponse<object> { Success = true, Data = MapToDto(updated) });
        }

        [HttpGet("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<List<ChronicleDraftDto>>>> ListDrafts(string id)
        {
            _ = _service.GetById(id, throwIfNotFound: true);
            var drafts = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.ChatOption, id);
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
            var versions = await _chronicleClient.ListVersionsAsync(DomainObjectsNames.ChatOption, id);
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

        [HttpDelete("{id}")]
        public ActionResult<ApiResponse<object>> Delete(string id)
        {
            _service.Delete(id);
            return Ok(new ApiResponse<object> { Success = true });
        }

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
            
            // Add name, enabled and protected at root level
            jsonToSend["name"] = newName;
            jsonToSend["enabled"] = original.Enabled;
            jsonToSend["protected"] = false; // Duplicated options should not be protected by default

            var chatOption = _service.CreateFromJson(jsonToSend.ToJsonString(), userId);
            return CreatedAtAction(nameof(GetById), new { id = chatOption.Id }, new ApiResponse<object> { Success = true, Data = MapToDto(chatOption) });
        }

        [HttpGet("{id}/preview")]
        public ActionResult<ApiResponse<object>> GetPreview(string id)
        {
            var chatOption = _service.GetById(id, throwIfNotFound: true);
            var previewData = _service.GetPreviewData(chatOption);
            return Ok(new ApiResponse<object> { Success = true, Data = previewData });
        }

        private object MapToDto(ChatOption p)
        {
            JsonObject root;
            try { root = JsonNode.Parse(p.PayloadJson) as JsonObject ?? new JsonObject(); }
            catch { root = new JsonObject(); }
            
            var dto = new JsonObject
            {
                ["id"] = p.Id,
                ["userId"] = p.UserId,
                ["name"] = p.Name,
                ["enabled"] = p.Enabled,
                ["protected"] = p.Protected,
                ["description"] = p.Description,
                ["updatedAt"] = p.UpdatedAt
            };

            foreach (var kv in root)
            {
                if (kv.Key == "id" || kv.Key == "userId" || kv.Key == "updatedAt" || kv.Key == "name" || kv.Key == "enabled" || kv.Key == "description" || kv.Key == "protected")
                    continue;
                dto[kv.Key] = kv.Value?.DeepClone();
            }
            return dto;
        }

        private static string? ExtractActionFromDataJson(string? dataJson)
        {
            if (string.IsNullOrWhiteSpace(dataJson)) return null;
            try
            {
                var json = System.Text.Json.JsonDocument.Parse(dataJson);
                if (json.RootElement.TryGetProperty("action", out var actionProp) && actionProp.ValueKind == System.Text.Json.JsonValueKind.String)
                    return actionProp.GetString();
            }
            catch { }
            return null;
        }
    }

    public class CreateChatOptionRequest
    {
        public string? UserId { get; set; }
        public string? Name { get; set; }
        public bool? Enabled { get; set; }
        public bool? Protected { get; set; }
        public string? Description { get; set; }
    }
}

