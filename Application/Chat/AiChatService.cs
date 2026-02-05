using Application.AiConfigurations;
using Application.ChatMessageLogs;
using Application.AiProviders.Providers;
using Application.Exceptions;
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
        Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? actionActivityId = null, string? messageId = null);
        Task<ChatResponse> ChatAsync(ActionActivity activity, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? messageId = null);
        Task<ChatResponse> ChatAsync(ChatEntity chat, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? messageId = null);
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

        public async Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? actionActivityId = null, string? messageId = null)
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
                MessageId = messageId,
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

                // Update the request log with the actual raw request if available from the provider
                if (!string.IsNullOrEmpty(response.RawRequest))
                {
                    requestLog.RawBodyRequest = response.RawRequest;
                    _chatMessageLogService.Update(requestLog);
                }

                var responseLog = new ChatMessageLog
                {
                    Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                    ChatSessionId = chatSessionId,
                    MessageId = messageId,
                    ActionActivityId = actionActivityId,
                    ProviderId = aiProviderId,
                    ProviderName = provider.Name,
                    ModelId = modelId,
                    ModelName = modelName ?? modelId,
                    ModelVersion = modelVersion ?? modelId,
                    MessageType = LogMessageType.Response,
                    ParentLogId = requestLog.Id,
                    ChatMessageLogRefId = requestLog.Id,
                    IsSuccessful = true,
                    ResultContent = response.Content,
                    InputTokens = response.InputTokens,
                    OutputTokens = response.OutputTokens,
                    TotalTokens = response.TotalTokens,
                    ExecutionDurationMs = stopwatch.ElapsedMilliseconds,
                    CreatedAt = DateTime.UtcNow,
                    RawBodyResponse = response.RawResponse,
                    RawBodyRequest = requestLog.RawBodyRequest
                };
                _chatMessageLogService.Add(responseLog);

                response.LogId = responseLog.Id;
                return response;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                var errorLog = new ChatMessageLog
                {
                    Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                    ChatSessionId = chatSessionId,
                    MessageId = messageId,
                    ActionActivityId = actionActivityId,
                    ProviderId = aiProviderId,
                    ProviderName = provider.Name,
                    ModelId = modelId,
                    ModelName = modelName ?? modelId,
                    ModelVersion = modelVersion ?? modelId,
                    MessageType = LogMessageType.Response,
                    ParentLogId = requestLog.Id,
                    ChatMessageLogRefId = requestLog.Id,
                    IsSuccessful = false,
                    ErrorMessage = ex.Message,
                    ExecutionDurationMs = stopwatch.ElapsedMilliseconds,
                    CreatedAt = DateTime.UtcNow,
                    RawBodyRequest = requestLog.RawBodyRequest
                };
                _chatMessageLogService.Add(errorLog);

                throw;
            }
        }

        public async Task<ChatResponse> ChatAsync(ActionActivity activity, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? messageId = null)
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

            var setupRequirements = ParseSetup(activity.Setup);

            return await ChatAsync(
                setupRequirements.ProviderId!, 
                setupRequirements.ModelId!, 
                enhancedSystemMessage.ToString().Trim(), 
                userMessage, 
                chatSessionId, 
                cancellationToken,
                activity.Id,
                messageId);
        }

        private static (string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ParseSetup(string? setupJson)
        {
            if (string.IsNullOrWhiteSpace(setupJson))
            {
                return (null, null, null, null);
            }

            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(setupJson);
                var root = doc.RootElement;
                var legacy = (
                    root.TryGetProperty("ChatOptionId", out var chatOptionId) && chatOptionId.ValueKind == System.Text.Json.JsonValueKind.String ? chatOptionId.GetString() : null,
                    root.TryGetProperty("ConversationProfileId", out var conversationProfileId) && conversationProfileId.ValueKind == System.Text.Json.JsonValueKind.String ? conversationProfileId.GetString() : null,
                    root.TryGetProperty("ProviderId", out var providerId) && providerId.ValueKind == System.Text.Json.JsonValueKind.String ? providerId.GetString() : null,
                    root.TryGetProperty("ModelId", out var modelId) && modelId.ValueKind == System.Text.Json.JsonValueKind.String ? modelId.GetString() : null
                );
                if (legacy.Item1 != null || legacy.Item2 != null || legacy.Item3 != null || legacy.Item4 != null)
                {
                    return legacy;
                }

                if (!TryGetProperty(root, "nodes", out var nodes) || nodes.ValueKind != System.Text.Json.JsonValueKind.Array)
                {
                    if (!TryGetProperty(root, "objects", out nodes) || nodes.ValueKind != System.Text.Json.JsonValueKind.Array)
                    {
                        return (null, null, null, null);
                    }
                }

                string? chatOption = null;
                string? conversationProfile = null;
                string? provider = null;
                string? model = null;

                foreach (var item in nodes.EnumerateArray())
                {
                    ExtractFromObject(item, ref chatOption, ref conversationProfile, ref provider, ref model);
                    if (!string.IsNullOrEmpty(chatOption) && !string.IsNullOrEmpty(provider) && !string.IsNullOrEmpty(model))
                    {
                        break;
                    }
                }

                return (chatOption, conversationProfile, provider, model);
            }
            catch
            {
                return (null, null, null, null);
            }
        }

        private static void ExtractFromObject(
            System.Text.Json.JsonElement element,
            ref string? chatOptionId,
            ref string? conversationProfileId,
            ref string? providerId,
            ref string? modelId)
        {
            if (TryGetProperty(element, "properties", out var properties) && properties.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                var functionality = ReadString(element, "functionality", "Functionality")?.Trim();
                if (string.Equals(functionality, "ai_agent", StringComparison.OrdinalIgnoreCase))
                {
                    if (TryGetProperty(properties, "aiAgent", out var aiAgent) &&
                        aiAgent.ValueKind == System.Text.Json.JsonValueKind.Object &&
                        TryGetProperty(aiAgent, "configuration", out var configuration) &&
                        configuration.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        if (TryGetProperty(configuration, "providerAndModel", out var providerAndModel) &&
                            providerAndModel.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            providerId ??= ReadString(providerAndModel, "ProviderId", "providerId");
                            modelId ??= ReadString(providerAndModel, "ModelId", "modelId");
                        }
                        if (TryGetProperty(configuration, "chatOption", out var chatOption) &&
                            chatOption.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            chatOptionId ??= ReadString(chatOption, "chatOptionId", "ChatOptionId");
                        }
                        if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                            conversationProfile.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            conversationProfileId ??= ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                        }
                    }
                }
                else if (TryGetProperty(properties, "mml", out var mml) && mml.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    var enabledValue = ReadBool(mml, "enabled");
                    if (enabledValue == true &&
                        TryGetProperty(mml, "configuration", out var configuration) &&
                        configuration.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        if (TryGetProperty(configuration, "providerAndModel", out var providerAndModel) &&
                            providerAndModel.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            providerId ??= ReadString(providerAndModel, "ProviderId", "providerId");
                            modelId ??= ReadString(providerAndModel, "ModelId", "modelId");
                        }
                        if (TryGetProperty(configuration, "chatOption", out var chatOption) &&
                            chatOption.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            chatOptionId ??= ReadString(chatOption, "chatOptionId", "ChatOptionId");
                        }
                        if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                            conversationProfile.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            conversationProfileId ??= ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                        }
                    }
                }
            }

            if (TryGetProperty(element, "nodes", out var nodes) && nodes.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var child in nodes.EnumerateArray())
                {
                    ExtractFromObject(child, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                    if (!string.IsNullOrEmpty(chatOptionId) && !string.IsNullOrEmpty(providerId) && !string.IsNullOrEmpty(modelId))
                    {
                        break;
                    }
                }
            }
            else if (TryGetProperty(element, "children", out var children) && children.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var child in children.EnumerateArray())
                {
                    ExtractFromObject(child, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                    if (!string.IsNullOrEmpty(chatOptionId) && !string.IsNullOrEmpty(providerId) && !string.IsNullOrEmpty(modelId))
                    {
                        break;
                    }
                }
            }
        }

        private static bool TryGetProperty(System.Text.Json.JsonElement element, string propertyName, out System.Text.Json.JsonElement value)
        {
            if (element.ValueKind == System.Text.Json.JsonValueKind.Object && element.TryGetProperty(propertyName, out value))
            {
                return true;
            }
            value = default;
            return false;
        }

        private static string? ReadString(System.Text.Json.JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (element.TryGetProperty(name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
            return null;
        }

        private static bool? ReadBool(System.Text.Json.JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (element.TryGetProperty(name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.True)
                {
                    return true;
                }
                if (element.TryGetProperty(name, out value) && value.ValueKind == System.Text.Json.JsonValueKind.False)
                {
                    return false;
                }
            }
            return null;
        }

        public async Task<ChatResponse> ChatAsync(ChatEntity chat, string systemMessage, string userMessage, string chatSessionId, CancellationToken cancellationToken, string? messageId = null)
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
                cancellationToken,
                messageId: messageId);
        }
    }
}

