using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using API.Controllers;
using Application;
using Application.AiConfigurations;
using Domain;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class GoogleCloudVertexAiProviderService : IAiProviderHttpService
    {
        private readonly ILogger<GoogleCloudVertexAiProviderService> _logger;
        private readonly IAiProviderRepository _aiProviderRepository;
        private readonly VertexImagen4UltraForImageGenerationAiProviderService _ultraService;
        private readonly VertexImagen4ForImageGenerationAiProviderService _normalService;
        private readonly VertexImagen4FastForImageGenerationAiProviderService _fastService;

        public GoogleCloudVertexAiProviderService(
            ILogger<GoogleCloudVertexAiProviderService> logger,
            IAiProviderRepository aiProviderRepository,
            VertexImagen4UltraForImageGenerationAiProviderService ultraService,
            VertexImagen4ForImageGenerationAiProviderService normalService,
            VertexImagen4FastForImageGenerationAiProviderService fastService)
        {
            _logger = logger;
            _aiProviderRepository = aiProviderRepository;
            _ultraService = ultraService;
            _normalService = normalService;
            _fastService = fastService;
        }

        public bool IsMultimodal(string model)
        {
            return true;
        }

        public async Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, CancellationToken cancellationToken)
        {
            var provider = _aiProviderRepository.GetById(aiProviderId);
            if (provider == null)
            {
                throw new ConfigurationException("ConfigurationError", "VertexAI provider not found.");
            }

            if (!provider.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "VertexAI provider is disabled.");
            }

            if (string.IsNullOrWhiteSpace(provider.Configuration))
            {
                throw new ConfigurationException("ConfigurationError", "VertexAI provider configuration is missing.");
            }

            var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (config == null || config.Models.Count == 0)
            {
                throw new ConfigurationException("ConfigurationError", "No models configured for VertexAI provider.");
            }

            var selectedModel = config.Models.FirstOrDefault(m => m.Id == modelId);
            if (selectedModel == null)
            {
                throw new ConfigurationException("ConfigurationError", "Selected model not found.");
            }

            if (!selectedModel.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "Selected model is disabled.");
            }

            // Combine system and user message for image generation if needed, 
            // or handle separately if the underlying service supports it.
            // For Imagen, we usually just use a prompt.
            var combinedPrompt = string.IsNullOrWhiteSpace(systemMessage) 
                ? userMessage 
                : $"{systemMessage}\n\n{userMessage}";

            // Dispatch based on ModelName (or Type)
            // The user specified naming conventions like "Imagen 4 Ultra for Image Generation"
            
            if (selectedModel.ModelName.Contains("Ultra", StringComparison.OrdinalIgnoreCase))
            {
                return await _ultraService.GenerateImageAsync(combinedPrompt, config, selectedModel, cancellationToken);
            }
            else if (selectedModel.ModelName.Contains("Fast", StringComparison.OrdinalIgnoreCase))
            {
                return await _fastService.GenerateImageAsync(combinedPrompt, config, selectedModel, cancellationToken);
            }
            else
            {
                // Default to normal Imagen 4 if not Ultra or Fast
                return await _normalService.GenerateImageAsync(combinedPrompt, config, selectedModel, cancellationToken);
            }
        }

        public async Task<ChatResponse> GetTextResponseAsync(string model, string systemMessage, string userMessage, string apiKey, CancellationToken cancellationToken)
        {
            return new ChatResponse
            {
                Content = "This is a Vertex AI Image service. Please use it for image generation.",
                Type = ChatResponseType.Text
            };
        }

        /*
        public async Task<PromptAnalysisResponse> AnalyzePromptAsync(string prompt, string model, string apiKey, CancellationToken cancellationToken)
        {
            return new PromptAnalysisResponse
            {
                responseText = "",
                useImageModel = true,
                useAudioModel = false
            };
        }
        */

        public async Task<string?> GenerateImageAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            return null;
        }

        public async Task<string?> GenerateAudioAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            return null;
        }
    }
}
