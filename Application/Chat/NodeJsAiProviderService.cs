using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Application.AiConfigurations;
using Application.Exceptions;
using Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace Application.Chat
{
    public class NodeJsAiProviderService : IAiProviderHttpService
    {
        private readonly ILogger<NodeJsAiProviderService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAiProviderRepository _aiProviderRepository;
        private readonly string _nodeJsServiceUrl;

        public NodeJsAiProviderService(
            ILogger<NodeJsAiProviderService> logger, 
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository,
            IConfiguration configuration)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _aiProviderRepository = aiProviderRepository;
            _nodeJsServiceUrl = configuration["AiChatService:Url"] ?? "http://localhost:3001/chat";
        }

        public bool IsMultimodal(string model)
        {
            return model.Contains("gemini", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, string? chatOptionJson, string? conversationProfilePreview, CancellationToken cancellationToken)
        {
            var provider = _aiProviderRepository.GetById(aiProviderId);
            if (provider == null)
            {
                throw new ConfigurationException("ConfigurationError", "Provider not found.");
            }

            var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration ?? "{}", new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var selectedModel = config?.Models?.Find(m => m.Id == modelId);
            var modelIdentifier = selectedModel?.ModelVersion ?? modelId;

            var requestBody = new
            {
                aiProviderName = provider.Provider,
                modelName = modelIdentifier,
                configuration = config,
                prompt = userMessage,
                systemMessage = systemMessage,
                chatOption = string.IsNullOrWhiteSpace(chatOptionJson) ? null : JsonSerializer.Deserialize<JsonElement>(chatOptionJson),
                conversationProfilePreview = conversationProfilePreview
            };

            var httpClient = _httpClientFactory.CreateClient();
            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await httpClient.PostAsync(_nodeJsServiceUrl, content, cancellationToken);
                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Node.js AI Service error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                    throw new Exception($"Node.js AI Service error: {response.StatusCode} - {responseContent}");
                }

                return JsonSerializer.Deserialize<ChatResponse>(responseContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) 
                    ?? throw new Exception("Failed to deserialize response from Node.js service");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Node.js AI Service");
                throw;
            }
        }

        public Task<ChatResponse> GetTextResponseAsync(string model, string systemMessage, string userMessage, string apiKey, CancellationToken cancellationToken)
        {
            throw new NotImplementedException("Use ChatAsync instead");
        }

        public Task<string?> GenerateImageAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            throw new NotImplementedException("Image generation via Node.js service not yet implemented");
        }

        public Task<string?> GenerateAudioAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            throw new NotImplementedException("Audio generation via Node.js service not yet implemented");
        }
    }
}
