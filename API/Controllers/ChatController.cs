using API.Services;
using Application;
using Application.AiConfigurations;
using Application.ChatMessageLogs;
using Application.Chat;
using Application.AiProviders.Providers;
using Application.Exceptions;
using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using Artasoft.Utils.Domain;
using Domain;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly GeminiAiProviderService _geminiService;
        private readonly DeepseekAiProviderService _deepseekService;
        private readonly GoogleCloudVertexAiProviderService _vertexAiService;
        private readonly GoogleCloudTextToSpeechAiProviderService _textToSpeechService;
        private readonly AiProviderService _aiProviderService;
        private readonly ChatOptionService _chatOptionService;
        private readonly ConversationProfileService _conversationProfileService;
        private readonly ChatMessageLogService _chatMessageLogService;
        private readonly ChatSessionService _chatSessionService;
        private readonly IActionActivityRepository _activityRepository;

        public ChatController(
            GeminiAiProviderService geminiService, 
            DeepseekAiProviderService deepseekService,
            GoogleCloudVertexAiProviderService vertexAiService,
            GoogleCloudTextToSpeechAiProviderService textToSpeechService,
            AiProviderService aiProviderService,
            ChatOptionService chatOptionService,
            ConversationProfileService conversationProfileService,
            ChatMessageLogService chatMessageLogService,
            ChatSessionService chatSessionService,
            IActionActivityRepository activityRepository)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
            _vertexAiService = vertexAiService;
            _textToSpeechService = textToSpeechService;
            _aiProviderService = aiProviderService;
            _chatOptionService = chatOptionService;
            _conversationProfileService = conversationProfileService;
            _chatMessageLogService = chatMessageLogService;
            _chatSessionService = chatSessionService;
            _activityRepository = activityRepository;
        }

        [HttpGet("configuration/{providerId}")]
        public IActionResult GetConfiguration(string providerId)
        {
            var provider = _aiProviderService.GetById(providerId);
            
            if (provider == null)
            {
                return NotFound($"Provider with ID {providerId} not found.");
            }
            
            return Ok(new 
            { 
                provider.Id, 
                provider.Name, 
                provider.Provider, 
                Configuration = provider.Configuration 
            });
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.AiProviderId) || string.IsNullOrWhiteSpace(request.ModelId))
            {
                return BadRequest("Invalid request. AiProviderId and ModelId are required.");
            }

            var requestLog = new ChatMessageLog
            {
                Id = NanoId.NewNanoId(),
                ChatSessionId = request.ChatSessionId ?? "unknown",
                MessageId = request.MessageId,
                ActionActivityId = request.ActionActivityId,
                ProviderId = request.AiProviderId,
                ModelId = request.ModelId,
                UserMessage = request.Prompt,
                MessageType = LogMessageType.Request,
                CreatedAt = DateTime.UtcNow,
                RawBodyRequest = JsonSerializer.Serialize(request)
            };

            try 
            {
                // Get the AI provider
                var provider = _aiProviderService.GetById(request.AiProviderId);
                
                if (provider == null)
                {
                    return BadRequest($"Unknown provider ID: {request.AiProviderId}");
                }

                requestLog.ProviderName = provider.Name ?? "Unknown";
                requestLog.ProviderId = provider.Id!;

                if (!provider.IsEnabled)
                {
                    return BadRequest($"Provider {provider.Name} is disabled.");
                }

                // Get model info from config
                try
                {
                    var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration ?? "{}", new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    var model = config?.Models.FirstOrDefault(m => m.Id == request.ModelId);
                    if (model != null)
                    {
                        requestLog.ModelName = model.ModelName;
                        requestLog.ModelVersion = model.ModelVersion;
                    }
                }
                catch { }

                // Prepare the enhanced prompt and capture previews
                var (systemMessage, userMessage, chatOptionMarkdown, profileMarkdown) = await PrepareEnhancedPromptWithLog(request);
                requestLog.SystemMessage = systemMessage;
                requestLog.ChatOptionMarkdown = chatOptionMarkdown;
                requestLog.ConversationProfileMarkdown = profileMarkdown;
                
            // Save user message to chat session if session ID is known
            string? userMessageId = request.MessageId;
            if (request.ChatSessionId != null && userMessageId != null)
            {
                // Update the user message with the requestLog.Id
                try
                {
                    _chatSessionService.UpdateMessageLogId(request.ChatSessionId, userMessageId, requestLog.Id);
                }
                catch { }
            }

                _chatMessageLogService.Add(requestLog);

                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                ChatResponse response;
                try
                {
                    IAiProviderHttpService service;
                    if (string.Equals(provider.Provider, AiProviderTypes.Gemini, StringComparison.OrdinalIgnoreCase))
                    {
                        service = _geminiService;
                    }
                    else if (string.Equals(provider.Provider, AiProviderTypes.Deepseek, StringComparison.OrdinalIgnoreCase))
                    {
                        service = _deepseekService;
                    }
                    else if (string.Equals(provider.Provider, AiProviderTypes.GoogleCloudVertexAI, StringComparison.OrdinalIgnoreCase))
                    {
                        service = _vertexAiService;
                    }
                    else if (string.Equals(provider.Provider, AiProviderTypes.GoogleCloudTextToSpeech, StringComparison.OrdinalIgnoreCase))
                    {
                        service = _textToSpeechService;
                    }
                    else
                    {
                        return BadRequest($"Unsupported provider: {provider.Provider}");
                    }

                    response = await service.ChatAsync(request.AiProviderId, request.ModelId, systemMessage, userMessage, cancellationToken);
                    stopwatch.Stop();

                    // Update Request Log with response details
                    requestLog.RawBodyRequest = response.RawRequest ?? requestLog.RawBodyRequest;
                    requestLog.RawBodyResponse = response.RawResponse;
                    requestLog.InputTokens = response.InputTokens;
                    requestLog.OutputTokens = response.OutputTokens;
                    requestLog.TotalTokens = response.TotalTokens;
                    requestLog.ExecutionDurationMs = stopwatch.ElapsedMilliseconds;
                    requestLog.IsSuccessful = true;
                    requestLog.ResultContent = response.Content;
                    _chatMessageLogService.Update(requestLog);

                    // Log Response
                    var responseLog = new ChatMessageLog
                    {
                        Id = NanoId.NewNanoId(),
                        ChatSessionId = requestLog.ChatSessionId,
                        MessageId = requestLog.MessageId,
                        ActionActivityId = requestLog.ActionActivityId,
                        ProviderId = requestLog.ProviderId,
                        ProviderName = requestLog.ProviderName,
                        ModelId = requestLog.ModelId,
                        ModelName = requestLog.ModelName,
                        ModelVersion = requestLog.ModelVersion,
                        MessageType = LogMessageType.Response,
                        ParentLogId = requestLog.Id,
                        ChatMessageLogRefId = requestLog.Id,
                        SystemMessage = requestLog.SystemMessage,
                        ChatOptionMarkdown = requestLog.ChatOptionMarkdown,
                        ConversationProfileMarkdown = requestLog.ConversationProfileMarkdown,
                        IsSuccessful = true,
                        ResultContent = response.Content,
                        InputTokens = response.InputTokens,
                        OutputTokens = response.OutputTokens,
                        TotalTokens = response.TotalTokens,
                        ExecutionDurationMs = stopwatch.ElapsedMilliseconds,
                        RawBodyResponse = response.RawResponse,
                        RawBodyRequest = requestLog.RawBodyRequest, // Add request to response log for completeness
                        CreatedAt = DateTime.UtcNow
                    };
                    _chatMessageLogService.Add(responseLog);

                    response.LogId = responseLog.Id;

                    return Ok(response);
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();

                    // Update Request Log with error details
                    requestLog.IsSuccessful = false;
                    requestLog.ErrorMessage = ex.Message;
                    requestLog.ExecutionDurationMs = stopwatch.ElapsedMilliseconds;
                    _chatMessageLogService.Update(requestLog);

                    var errorLog = new ChatMessageLog
                    {
                        Id = NanoId.NewNanoId(),
                        ChatSessionId = requestLog.ChatSessionId,
                        MessageId = requestLog.MessageId,
                        ActionActivityId = requestLog.ActionActivityId,
                        ProviderId = requestLog.ProviderId,
                        ProviderName = requestLog.ProviderName,
                        ModelId = requestLog.ModelId,
                        ModelName = requestLog.ModelName,
                        ModelVersion = requestLog.ModelVersion,
                        MessageType = LogMessageType.Response,
                        ParentLogId = requestLog.Id,
                        ChatMessageLogRefId = requestLog.Id,
                        SystemMessage = requestLog.SystemMessage,
                        ChatOptionMarkdown = requestLog.ChatOptionMarkdown,
                        ConversationProfileMarkdown = requestLog.ConversationProfileMarkdown,
                        IsSuccessful = false,
                        ErrorMessage = ex.Message,
                        ExecutionDurationMs = stopwatch.ElapsedMilliseconds,
                        RawBodyRequest = requestLog.RawBodyRequest,
                        CreatedAt = DateTime.UtcNow
                    };
                    _chatMessageLogService.Add(errorLog);
                    throw;
                }
            }
            catch (ConfigurationException ex)
            {
                return BadRequest(new 
                { 
                    type = "ConfigurationError", 
                    message = ex.Message, 
                    providerId = request.AiProviderId 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("logs/session/{sessionId}")]
        public IActionResult GetLogsBySession(string sessionId)
        {
            var logs = _chatMessageLogService.GetByChatSessionId(sessionId);
            return Ok(logs);
        }

        [HttpGet("logs/{id}")]
        public IActionResult GetLogById(string id)
        {
            var log = _chatMessageLogService.GetById(id);
            if (log == null) return NotFound();
            return Ok(log);
        }

        [HttpGet("logs/message/{messageId}")]
        public IActionResult GetLogsByMessage(string messageId)
        {
            var logs = _chatMessageLogService.GetByMessageId(messageId);
            return Ok(logs);
        }

        private async Task<(string SystemMessage, string UserMessage, string? ChatOptionPreview, string? ProfilePreview)> PrepareEnhancedPromptWithLog(ChatRequest request)
        {
            var (sys, usr, chatOptionPreview, profilePreview) = await PrepareEnhancedPrompt(request);
            return (sys, usr, chatOptionPreview, profilePreview);
        }

        private async Task<(string SystemMessage, string UserMessage, string? ChatOptionPreview, string? ProfilePreview)> PrepareEnhancedPrompt(ChatRequest request)
        {
            var systemSb = new System.Text.StringBuilder();
            var userSb = new System.Text.StringBuilder();
            string? chatOptionPreview = null;
            string? profilePreview = null;

            // 0. Try to get previews from Action Activity Cached Preferences if provided
            if (!string.IsNullOrWhiteSpace(request.ActionActivityId))
            {
                var activity = await _activityRepository.GetByIdAsync(request.ActionActivityId);
                if (activity != null && !string.IsNullOrWhiteSpace(activity.CachedPreferences))
                {
                    try
                    {
                        var root = JsonNode.Parse(activity.CachedPreferences) as JsonObject;
                        if (root != null)
                        {
                            if (root["ChatOption"] is JsonObject coLog && coLog["PreviewContent"] != null)
                            {
                                chatOptionPreview = coLog["PreviewContent"]?.GetValue<string>();
                            }

                            if (root["ConversationProfile"] is JsonObject cpLog && cpLog["PreviewContent"] != null)
                            {
                                profilePreview = cpLog["PreviewContent"]?.GetValue<string>();
                            }
                        }
                    }
                    catch { }
                }
            }

            // 1. Get Chat Options Preview (System Message Part)
            ChatOptionsDto? chatOptionsData = null;
            if (!string.IsNullOrWhiteSpace(request.ChatOptionId))
            {
                var chatOption = _chatOptionService.GetById(request.ChatOptionId);
                if (chatOption != null)
                {
                    if (string.IsNullOrEmpty(chatOptionPreview))
                    {
                        chatOptionPreview = _chatOptionService.GetPreviewData(chatOption);
                    }
                    
                    systemSb.AppendLine(chatOptionPreview);
                    systemSb.AppendLine();

                    try
                    {
                        chatOptionsData = JsonSerializer.Deserialize<ChatOptionsDto>(chatOption.PayloadJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    }
                    catch { }
                }
            }
            else if (!string.IsNullOrEmpty(chatOptionPreview))
            {
                systemSb.AppendLine(chatOptionPreview);
                systemSb.AppendLine();
            }

            // 2. Get Conversation Profile Preview (System Message Part)
            if (!string.IsNullOrWhiteSpace(request.ConversationProfileId))
            {
                var profile = _conversationProfileService.GetById(request.ConversationProfileId);
                if (profile != null)
                {
                    if (string.IsNullOrEmpty(profilePreview))
                    {
                        profilePreview = _conversationProfileService.GetPreviewData(profile);
                    }
                    
                    systemSb.AppendLine(profilePreview);
                    systemSb.AppendLine();
                }
            }
            else if (!string.IsNullOrEmpty(profilePreview))
            {
                systemSb.AppendLine(profilePreview);
                systemSb.AppendLine();
            }

            // 3. Process Chat Summary (User Message Part or System Message Part? User says System Message is for config/restriction)
            // Summary is context, so let's keep it in User Message for now or as context.
            bool includeSummary = chatOptionsData?.Basic?.IncludeSummary ?? chatOptionsData?.SummaryManagement?.Enabled ?? false;
            if (includeSummary && !string.IsNullOrWhiteSpace(request.ChatSummary))
            {
                userSb.AppendLine("[Chat Summary]");
                userSb.AppendLine(request.ChatSummary);
                userSb.AppendLine();
            }

            // 4. Process Context Messages
            var contextManagement = chatOptionsData?.ContextManagement;
            if (request.ContextMessages != null && request.ContextMessages.Any())
            {
                var messagesToInclude = request.ContextMessages;

                // Filter by type if specified
                if (contextManagement?.IncludeMessageTypes != null && contextManagement.IncludeMessageTypes.Any())
                {
                    var allowedTypes = contextManagement.IncludeMessageTypes.Select(t => t.ToLower()).ToList();
                    messagesToInclude = messagesToInclude.Where(m => 
                    {
                        var role = m.Role?.ToLower() ?? m.Type?.ToLower() ?? "";
                        if (allowedTypes.Contains(role)) return true;
                        if (role == "provider" && allowedTypes.Contains("assistant")) return true;
                        return false;
                    }).ToList();
                }

                // Filter system messages if requested
                if (contextManagement?.ExcludeSystemMessages == true)
                {
                    messagesToInclude = messagesToInclude.Where(m => 
                        !(m.Role?.Equals("system", StringComparison.OrdinalIgnoreCase) == true) &&
                        !(m.Type?.Equals("system", StringComparison.OrdinalIgnoreCase) == true)
                    ).ToList();
                }

                // Take latest messages
                int maxMessages = contextManagement?.MaxMessagesToInclude ?? chatOptionsData?.Basic?.ContextMessageCount ?? 10;
                if (messagesToInclude.Count > maxMessages)
                {
                    messagesToInclude = messagesToInclude.Skip(messagesToInclude.Count - maxMessages).ToList();
                }

                if (messagesToInclude.Any())
                {
                    userSb.AppendLine("[Context Messages]");
                    foreach (var msg in messagesToInclude)
                    {
                        var role = msg.Role ?? msg.Type ?? "Unknown";
                        var content = msg.Content ?? msg.Message ?? "";

                        if (contextManagement?.TruncateLongMessages == true && content.Length > contextManagement.MaxMessageLength)
                        {
                            content = content.Substring(0, contextManagement.MaxMessageLength) + "... [truncated]";
                        }

                        userSb.AppendLine($"{role}: {content}");
                    }
                    userSb.AppendLine();
                }
            }

            userSb.AppendLine("Current Prompt:");
            userSb.AppendLine(request.Prompt);

            return (systemSb.ToString().Trim(), userSb.ToString().Trim(), chatOptionPreview, profilePreview);
        }

    }

    public class PromptAnalysisResponse
    {
        public string responseText { get; set; } = string.Empty;
        public bool useImageModel { get; set; }
        public bool useAudioModel { get; set; }
        public int? InputTokens { get; set; }
        public int? OutputTokens { get; set; }
        public int? TotalTokens { get; set; }
    }
}
