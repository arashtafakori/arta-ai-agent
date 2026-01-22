using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application;
using Application.Chat;
using Artasoft.ActionFramework.Application;
using Artasoft.Utils.Api;
using Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly AiChatService _aiChatService;
        private readonly ChatSessionService _chatSessionService;
        private readonly ChatService _chatService;
        private readonly AiProviderService _aiProviderService;
        private readonly IActionActivityRepository _activityRepository;

        public ChatController(
            AiChatService aiChatService,
            ChatSessionService chatSessionService,
            ChatService chatService,
            AiProviderService aiProviderService,
            IActionActivityRepository activityRepository)
        {
            _aiChatService = aiChatService;
            _chatSessionService = chatSessionService;
            _chatService = chatService;
            _aiProviderService = aiProviderService;
            _activityRepository = activityRepository;
        }

        [HttpPost]
        public async Task<ActionResult<ChatResponse>> Chat([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Prompt))
                return BadRequest(new ApiResponse<ChatResponse>
                {
                    Success = false,
                    Error = new ApiError { Code = "ValidationError", Message = "Prompt is required" }
                });

            ChatResponse response;

            if (!string.IsNullOrWhiteSpace(request.ActionActivityId))
            {
                var activity = await _activityRepository.GetByIdAsync(request.ActionActivityId);
                if (activity == null)
                    return NotFound(new ApiResponse<ChatResponse>
                    {
                        Success = false,
                        Error = new ApiError { Code = "NotFound", Message = "Action activity not found" }
                    });

                response = await _aiChatService.ChatAsync(activity, "", request.Prompt, request.ChatSessionId ?? "", cancellationToken, request.MessageId);
            }
            else
            {
                Chat? chat = null;
                if (!string.IsNullOrEmpty(request.ChatSessionId))
                {
                    var session = _chatSessionService.GetById(request.ChatSessionId);
                    if (session != null && !string.IsNullOrEmpty(session.ChatId))
                    {
                        chat = await _chatService.GetByIdAsync(session.ChatId);
                    }
                }

                // If no chat entity found for session, try to get general or specific chat for user
                if (chat == null)
                {
                    // For now we don't know the mode/provider here easily without session, 
                    // but we can try to use what's in the request
                    // Actually, if ChatSessionId is provided, we should probably have linked it already.
                }

                if (chat != null)
                {
                    response = await _aiChatService.ChatAsync(chat, "", request.Prompt, request.ChatSessionId ?? "", cancellationToken, request.MessageId);
                }
                else
                {
                    response = await _aiChatService.ChatAsync(request.AiProviderId, request.ModelId, "", request.Prompt, request.ChatSessionId ?? "", cancellationToken, messageId: request.MessageId);
                }
            }

            return Ok(response);
        }

        [HttpGet("get-or-create")]
        public async Task<ActionResult<Chat>> GetOrCreateChat([FromQuery] string? chatMode, [FromQuery] string? providerId)
        {
            var chat = await _chatService.GetOrCreateChatAsync(chatMode, providerId);
            return Ok(chat);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateChat(string id, [FromBody] UpdateChatRequest request)
        {
            await _chatService.UpdateChatAsync(id, request.ChatOptionId, request.ConversationProfileId, request.ProviderId, request.ModelId);
            return NoContent();
        }

        [HttpGet("configuration/{id}")]
        public ActionResult GetConfiguration(string id)
        {
            var provider = _aiProviderService.GetById(id);
            if (provider == null) return NotFound();

            return Ok(new { configuration = provider.Configuration });
        }
    }

    public class UpdateChatRequest
    {
        public string? ChatOptionId { get; set; }
        public string? ConversationProfileId { get; set; }
        public string? ProviderId { get; set; }
        public string? ModelId { get; set; }
    }
}
