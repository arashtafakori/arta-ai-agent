using API.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application;
using System.Text.Json;
using Domain;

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

        public ChatController(
            GeminiAiProviderService geminiService, 
            DeepseekAiProviderService deepseekService,
            GoogleCloudVertexAiProviderService vertexAiService,
            GoogleCloudTextToSpeechAiProviderService textToSpeechService,
            AiProviderService aiProviderService,
            ChatOptionService chatOptionService,
            ConversationProfileService conversationProfileService)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
            _vertexAiService = vertexAiService;
            _textToSpeechService = textToSpeechService;
            _aiProviderService = aiProviderService;
            _chatOptionService = chatOptionService;
            _conversationProfileService = conversationProfileService;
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

            try 
            {
                // Get the AI provider
                var provider = _aiProviderService.GetById(request.AiProviderId);
                
                if (provider == null)
                {
                    return BadRequest($"Unknown provider ID: {request.AiProviderId}");
                }

                if (!provider.IsEnabled)
                {
                    return BadRequest($"Provider {provider.Name} is disabled.");
                }

                // Prepare the enhanced prompt
                var (systemMessage, userMessage) = await PrepareEnhancedPrompt(request);

                ChatResponse response;
                if (string.Equals(provider.Provider, AiProviderTypes.Gemini, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _geminiService.ChatAsync(request.AiProviderId, request.ModelId, systemMessage, userMessage, cancellationToken);
                }
                else if (string.Equals(provider.Provider, AiProviderTypes.Deepseek, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _deepseekService.ChatAsync(request.AiProviderId, request.ModelId, systemMessage, userMessage, cancellationToken);
                }
                else if (string.Equals(provider.Provider, AiProviderTypes.GoogleCloudVertexAI, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _vertexAiService.ChatAsync(request.AiProviderId, request.ModelId, systemMessage, userMessage, cancellationToken);
                }
                else if (string.Equals(provider.Provider, AiProviderTypes.GoogleCloudTextToSpeech, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _textToSpeechService.ChatAsync(request.AiProviderId, request.ModelId, systemMessage, userMessage, cancellationToken);
                }
                else
                {
                    return BadRequest($"Unsupported provider: {provider.Provider}");
                }

                return Ok(response);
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
                // In a real app, we might want to map specific exceptions to status codes
                // But for now, we return 500 with the message as requested (handled on frontend or shown as error)
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private async Task<(string SystemMessage, string UserMessage)> PrepareEnhancedPrompt(ChatRequest request)
        {
            var systemSb = new System.Text.StringBuilder();
            var userSb = new System.Text.StringBuilder();

            // 1. Get Chat Options Preview (System Message Part)
            ChatOptionsDto? chatOptionsData = null;
            if (request.ChatOptions != null)
            {
                var chatOption = GetChatOptionFromObject(request.ChatOptions);
                if (chatOption != null)
                {
                    var preview = _chatOptionService.GetPreviewData(chatOption);
                    systemSb.AppendLine(preview);
                    systemSb.AppendLine();

                    try
                    {
                        chatOptionsData = JsonSerializer.Deserialize<ChatOptionsDto>(chatOption.PayloadJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    }
                    catch { }
                }
            }

            // 2. Get Conversation Profile Preview (System Message Part)
            if (request.ConversationProfile != null)
            {
                var profile = GetConversationProfileFromObject(request.ConversationProfile);
                if (profile != null)
                {
                    var preview = _conversationProfileService.GetPreviewData(profile);
                    systemSb.AppendLine(preview);
                    systemSb.AppendLine();
                }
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

            // 5. Original Prompt
            userSb.AppendLine("Current Prompt:");
            userSb.AppendLine(request.Prompt);

            return (systemSb.ToString().Trim(), userSb.ToString().Trim());
        }

        private ChatOption? GetChatOptionFromObject(object obj)
        {
            if (obj is string id) return _chatOptionService.GetById(id);
            if (obj is JsonElement elem)
            {
                if (elem.ValueKind == JsonValueKind.String) return _chatOptionService.GetById(elem.GetString()!);
                var json = elem.GetRawText();
                return new ChatOption("temp", "temp", "temp", true, false, json);
            }
            return null;
        }

        private ConversationProfile? GetConversationProfileFromObject(object obj)
        {
            if (obj is string id) return _conversationProfileService.GetById(id);
            if (obj is JsonElement elem)
            {
                if (elem.ValueKind == JsonValueKind.String) return _conversationProfileService.GetById(elem.GetString()!);
                var json = elem.GetRawText();
                return new ConversationProfile("temp", "temp", "temp", true, json, "temp");
            }
            return null;
        }
    }

    public class PromptAnalysisResponse
    {
        public string responseText { get; set; } = string.Empty;
        public bool useImageModel { get; set; }
        public bool useAudioModel { get; set; }
    }
}
