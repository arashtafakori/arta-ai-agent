using Microsoft.AspNetCore.Mvc;
using Application;
using Domain;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Api;
using Microsoft.AspNetCore.Authorization;
using API.ChronicleClientService;
using Artasoft.Utils.Application;

namespace API.Controllers
{
    [ApiController] 
    [Route("api/v1/chat-sessions")]
    [Authorize]
    public class ChatSessionController : ControllerBase
    {
        private readonly ChatSessionService _service;
        private readonly IChronicleClient _chronicleClient;

        public ChatSessionController(ChatSessionService service, IChronicleClient chronicleClient)
        {
            _service = service;
            _chronicleClient = chronicleClient;
        }

        [HttpGet]
        public ActionResult<ApiResponse<List<ChatSessionDto>>> Get()
        {
            var items = _service.List().ToList();
            var list = items.Select(cs => new ChatSessionDto
            {
                Id = cs.Id,
                UserId = cs.UserId,
                Title = cs.Title,
                LastSummary = cs.LastSummary,
                IsPinned = cs.IsPinned,
                IsTemporaryChat = cs.IsTemporaryChat,
                IsActionSession = cs.IsActionSession,
                VersionId = cs.VersionId,
                UpdatedAt = cs.UpdatedAt,
                CreatedAt = cs.CreatedAt,
                MessageCount = cs.Messages.Count,
                LastMessageAt = cs.Messages.Any() ? cs.Messages.Max(m => m.SentAt) : cs.CreatedAt
            }).ToList();

            return Ok(new ApiResponse<List<ChatSessionDto>>
            {
                Success = true,
                Data = list,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpGet("{id}")]
        public ActionResult<ApiResponse<ChatSessionDetailDto>> GetById(string id)
        {
            var cs = _service.GetById(id, throwIfNotFound: true);
            var dto = new ChatSessionDetailDto
            {
                Id = cs.Id,
                UserId = cs.UserId,
                Title = cs.Title,
                LastSummary = cs.LastSummary,
                IsPinned = cs.IsPinned,
                IsTemporaryChat = cs.IsTemporaryChat,
                IsActionSession = cs.IsActionSession,
                VersionId = cs.VersionId,
                UpdatedAt = cs.UpdatedAt,
                CreatedAt = cs.CreatedAt,
                Messages = cs.Messages.Select(m => new ChatMessageDto
                {
                    Id = m.Id,
                    ChatSessionId = m.ChatSessionId,
                    Sender = m.Sender.ToString(),
                    Content = m.Content,
                    SentAt = m.SentAt,
                    IsError = m.IsError,
                    ErrorDetails = m.ErrorDetails,
                    LogId = m.LogId,
                    VersionId = m.VersionId,
                    UpdatedAt = m.UpdatedAt
                }).ToList()
            };

            return Ok(new ApiResponse<ChatSessionDetailDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpPost]
        public ActionResult<ApiResponse<ChatSessionDto>> Create([FromBody] CreateChatSessionRequest request)
        {
            var cs = _service.Create(request.Title, request.IsTemporaryChat, request.IsActionSession, request.ChatId);
            var dto = new ChatSessionDto
            {
                Id = cs.Id,
                UserId = cs.UserId,
                ChatId = cs.ChatId,
                Title = cs.Title,
                LastSummary = cs.LastSummary,
                IsPinned = cs.IsPinned,
                IsTemporaryChat = cs.IsTemporaryChat,
                IsActionSession = cs.IsActionSession,
                VersionId = cs.VersionId,
                UpdatedAt = cs.UpdatedAt,
                CreatedAt = cs.CreatedAt,
                MessageCount = cs.Messages.Count,
                LastMessageAt = cs.CreatedAt
            };

            return CreatedAtAction(nameof(Get), new { }, new ApiResponse<ChatSessionDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpPut("title")]
        public ActionResult<ApiResponse<ChatSessionDto>> UpdateTitle([FromBody] UpdateChatSessionTitleRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Id))
            {
                return BadRequest(new ApiResponse<ChatSessionDto>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ValidationError", Message = "Id is required" },
                    Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            _service.UpdateTitle(request.Id!, request.Title);
            var updated = _service.GetById(request.Id!);
            var dto = updated == null ? null : new ChatSessionDto
            {
                Id = updated.Id,
                Title = updated.Title,
                LastSummary = updated.LastSummary,
                IsPinned = updated.IsPinned,
                VersionId = updated.VersionId,
                UpdatedAt = updated.UpdatedAt,
                CreatedAt = updated.CreatedAt,
                MessageCount = updated.Messages.Count,
                LastMessageAt = updated.Messages.Any() ? updated.Messages.Max(m => m.SentAt) : updated.CreatedAt
            };

            return Ok(new ApiResponse<ChatSessionDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpPut("pin/{id}")]
        public ActionResult<ApiResponse<ChatSessionDto>> TogglePin(string id)
        {
            _service.TogglePin(id);
            var updated = _service.GetById(id);
            var dto = updated == null ? null : new ChatSessionDto
            {
                Id = updated.Id,
                Title = updated.Title,
                LastSummary = updated.LastSummary,
                IsPinned = updated.IsPinned,
                VersionId = updated.VersionId,
                UpdatedAt = updated.UpdatedAt,
                CreatedAt = updated.CreatedAt,
                MessageCount = updated.Messages.Count,
                LastMessageAt = updated.Messages.Any() ? updated.Messages.Max(m => m.SentAt) : updated.CreatedAt
            };

            return Ok(new ApiResponse<ChatSessionDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpPost("{id}/messages")]
        public ActionResult<ApiResponse<ChatMessageDto>> AddMessage(string id, [FromBody] AddChatMessageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Content))
            {
                return BadRequest(new ApiResponse<ChatMessageDto>
                {
                    Success = false,
                    Data = null,
                    Error = new ApiError { Code = "ValidationError", Message = "Content is required" },
                    Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
                });
            }

            var sender = request.Sender?.ToLower() == "ai" ? MessageSender.AI : MessageSender.User;
            var message = _service.AddMessage(id, sender, request.Content, request.IsError, request.ErrorDetails, request.LogId);
            var dto = new ChatMessageDto
            {
                Id = message.Id,
                ChatSessionId = message.ChatSessionId,
                Sender = message.Sender.ToString(),
                Content = message.Content,
                SentAt = message.SentAt,
                IsError = message.IsError,
                ErrorDetails = message.ErrorDetails,
                LogId = message.LogId,
                VersionId = message.VersionId,
                UpdatedAt = message.UpdatedAt
            };

            return Ok(new ApiResponse<ChatMessageDto>
            {
                Success = true,
                Data = dto,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpDelete("{id}")]
        public ActionResult<ApiResponse<object>> Delete(string id)
        {
            _service.Delete(id);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = null,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }
        [HttpGet("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<List<ChronicleDraftDto>>>> ListDrafts(string id)
        {
            var cs = _service.GetById(id, throwIfNotFound: true);
            var drafts = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.ChatSession, id);
            var ordered = drafts.Where(d => d.IsDraft).OrderByDescending(d => d.CreatedAt).ToList();

            var results = ordered.Select(d => new ChronicleDraftDto
            {
                Id = d.Id,
                DataJson = d.DataJson,
                CreatedAt = d.CreatedAt,
                CreatedBy = d.CreatedBy,
                MediaReferences = new List<API.MediaClientService.MediaReferenceDto>()
            }).ToList();

            return Ok(new ApiResponse<List<ChronicleDraftDto>>
            {
                Success = true,
                Data = results,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }
        [HttpDelete("{id}/drafts/{draftId}")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDraft(string id, string draftId)
        {
            var cs = _service.GetById(id, throwIfNotFound: true);
            var result = await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = result,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }

        [HttpDelete("{id}/drafts")]
        public async Task<ActionResult<ApiResponse<object>>> DeleteDrafts(string id)
        {
            var cs = _service.GetById(id, throwIfNotFound: true);
            var result = await _chronicleClient.DeleteDraftsAsync(DomainObjectsNames.ChatSession, id);
            return Ok(new ApiResponse<object>
            {
                Success = true,
                Data = result,
                Error = null,
                Meta = new ApiMeta { Timestamp = DateTime.UtcNow.ToString("o"), RequestId = HttpContext.TraceIdentifier }
            });
        }
    }
    public class ChatSessionDto
    {
        public string? Id { get; set; }
        public string? UserId { get; set; }
        public string? ChatId { get; set; }
        public string? Title { get; set; }
        public string? LastSummary { get; set; }
        public bool IsPinned { get; set; }
        public bool IsTemporaryChat { get; set; }
        public bool IsActionSession { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CreatedAt { get; set; }
        public int MessageCount { get; set; }
        public DateTime? LastMessageAt { get; set; }
    }

    public class ChatSessionDetailDto : ChatSessionDto
    {
        public List<ChatMessageDto> Messages { get; set; } = new();
    }

    public class ChatMessageDto
    {
        public string? Id { get; set; }
        public string? UserId { get; set; }
        public string? ChatSessionId { get; set; }
        public string? Sender { get; set; } // "User" or "AI"
        public string? Content { get; set; }
        public DateTime? SentAt { get; set; }
        public bool IsError { get; set; }
        public string? ErrorDetails { get; set; }
        public string? LogId { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class CreateChatSessionRequest
    {
        public string? ChatId { get; set; }
        public string? Title { get; set; }
        public bool IsTemporaryChat { get; set; }
        public bool IsActionSession { get; set; }
    }

    public class UpdateChatSessionTitleRequest
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
    }

    public class AddChatMessageRequest
    {
        public string? Sender { get; set; } // "User" or "AI"
        public string? Content { get; set; }
        public bool IsError { get; set; }
        public string? ErrorDetails { get; set; }
        public string? LogId { get; set; }
    }
}
