using Application.AiConfigurations;
using Application.ChatMessageLogs;
using Application.AiProviders.Providers;
using Application.Exceptions;
using Artasoft.ActionFramework.Domain;
using Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Artasoft.Utils.Application;
using ChatEntity = Domain.Chat;

namespace Application.Chat
{
    public interface IAiChatService
    {
        Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? actionActivityId = null);
        Task<ChatResponse> ChatAsync(ActionActivity activity, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken);
        Task<ChatResponse> ChatAsync(ChatEntity chat, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken);
    }

    public class AiChatService : IAiChatService
    {
        private readonly GeminiAiProviderService _geminiService;
        private readonly DeepseekAiProviderService _deepseekService;
        private readonly GoogleCloudVertexAiProviderService _vertexAiService;
        private readonly GoogleCloudTextToSpeechAiProviderService _textToSpeechService;
        private readonly AiProviderService _aiProviderService;
        private readonly ChatMessageLogService _chatMessageLogService;
        private readonly ChatSessionService _chatSessionService;

        public AiChatService(
            GeminiAiProviderService geminiService,
            DeepseekAiProviderService deepseekService,
            GoogleCloudVertexAiProviderService vertexAiService,
            GoogleCloudTextToSpeechAiProviderService textToSpeechService,
            AiProviderService aiProviderService,
            ChatMessageLogService chatMessageLogService,
            ChatSessionService chatSessionService)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
            _vertexAiService = vertexAiService;
            _textToSpeechService = textToSpeechService;
            _aiProviderService = aiProviderService;
            _chatMessageLogService = chatMessageLogService;
            _chatSessionService = chatSessionService;
        }

        public async Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? actionActivityId = null)
        {
            var provider = _aiProviderService.GetById(aiProviderId);
            if (provider == null) throw new ApplicationValidationException($"Provider {aiProviderId} not found");

            IAiProviderHttpService service = provider.Provider switch
            {
                AiProviderTypes.Gemini => _geminiService,
                AiProviderTypes.Deepseek => _deepseekService,
                AiProviderTypes.GoogleCloudVertexAI => _vertexAiService,
                AiProviderTypes.GoogleCloudTextToSpeech => _textToSpeechService,
                _ => throw new ApplicationValidationException($"Unsupported provider: {provider.Provider}")
            };

            string? modelName = null;
            string? modelVersion = null;

            if (!string.IsNullOrWhiteSpace(provider.Configuration))
            {
                try
                {
                    var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    var model = config?.Models?.FirstOrDefault(m => m.Id == modelId);
                    if (model != null)
                    {
                        modelName = model.ModelName;
                        modelVersion = model.ModelVersion;
                    }
                }
                catch { }
            }

            var requestLog = new ChatMessageLog
            {
                Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                ChatSessionId = chatSessionId,
                ActionActivityId = actionActivityId,
                ProviderId = aiProviderId,
                ProviderName = provider.Name,
                ModelId = modelId,
                ModelName = modelName ?? modelId,
                ModelVersion = modelVersion ?? modelId,
                UserMessage = userMessage,
                SystemMessage = systemMessage,
                MessageType = LogMessageType.Request,
                CreatedAt = DateTime.UtcNow,
                RawBodyRequest = "Action request"
            };
            
            _chatMessageLogService.Add(requestLog);

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                var response = await service.ChatAsync(aiProviderId, modelId, systemMessage, userMessage, cancellationToken);
                stopwatch.Stop();

                requestLog.RawBodyResponse = response.RawResponse;
                requestLog.InputTokens = response.InputTokens;
                requestLog.OutputTokens = response.OutputTokens;
                requestLog.TotalTokens = response.TotalTokens;
                requestLog.ExecutionDurationMs = stopwatch.ElapsedMilliseconds;
                requestLog.IsSuccessful = true;
                requestLog.ResultContent = response.Content;
                _chatMessageLogService.Update(requestLog);

                return response;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                requestLog.IsSuccessful = false;
                requestLog.ErrorMessage = ex.Message;
                requestLog.ExecutionDurationMs = stopwatch.ElapsedMilliseconds;
                _chatMessageLogService.Update(requestLog);
                throw;
            }
        }

        public async Task<ChatResponse> ChatAsync(ActionActivity activity, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken)
        {
            if (activity == null) throw new ArgumentNullException(nameof(activity));

            var enhancedSystemMessage = new System.Text.StringBuilder();

            if (!string.IsNullOrWhiteSpace(activity.CachedPreferences))
            {
                try
                {
                    var root = JsonNode.Parse(activity.CachedPreferences) as JsonObject;
                    if (root != null)
                    {
                        if (root["ChatOption"] is JsonObject coLog && coLog["PreviewContent"] != null)
                        {
                            var preview = coLog["PreviewContent"]?.GetValue<string>();
                            if (!string.IsNullOrWhiteSpace(preview))
                            {
                                enhancedSystemMessage.AppendLine(preview);
                                enhancedSystemMessage.AppendLine();
                            }
                        }

                        if (root["ConversationProfile"] is JsonObject cpLog && cpLog["PreviewContent"] != null)
                        {
                            var preview = cpLog["PreviewContent"]?.GetValue<string>();
                            if (!string.IsNullOrWhiteSpace(preview))
                            {
                                enhancedSystemMessage.AppendLine(preview);
                                enhancedSystemMessage.AppendLine();
                            }
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrWhiteSpace(systemMessage))
            {
                enhancedSystemMessage.Append(systemMessage);
            }

            return await ChatAsync(
                activity.ProviderId!, 
                activity.ModelId!, 
                enhancedSystemMessage.ToString().Trim(), 
                userMessage, 
                chatSessionId, 
                cancellationToken,
                activity.Id);
        }

        public async Task<ChatResponse> ChatAsync(ChatEntity chat, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken)
        {
            if (chat == null) throw new ArgumentNullException(nameof(chat));

            var enhancedSystemMessage = new System.Text.StringBuilder();

            if (!string.IsNullOrWhiteSpace(chat.CachedPreferences))
            {
                try
                {
                    var root = JsonNode.Parse(chat.CachedPreferences) as JsonObject;
                    if (root != null)
                    {
                        if (root["ChatOption"] is JsonObject coLog && coLog["PreviewContent"] != null)
                        {
                            var preview = coLog["PreviewContent"]?.GetValue<string>();
                            if (!string.IsNullOrWhiteSpace(preview))
                            {
                                enhancedSystemMessage.AppendLine(preview);
                                enhancedSystemMessage.AppendLine();
                            }
                        }

                        if (root["ConversationProfile"] is JsonObject cpLog && cpLog["PreviewContent"] != null)
                        {
                            var preview = cpLog["PreviewContent"]?.GetValue<string>();
                            if (!string.IsNullOrWhiteSpace(preview))
                            {
                                enhancedSystemMessage.AppendLine(preview);
                                enhancedSystemMessage.AppendLine();
                            }
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrWhiteSpace(systemMessage))
            {
                enhancedSystemMessage.Append(systemMessage);
            }

            return await ChatAsync(
                chat.ProviderId!,
                chat.ModelId!,
                enhancedSystemMessage.ToString().Trim(),
                userMessage,
                chatSessionId,
                cancellationToken);
        }
    }
}

