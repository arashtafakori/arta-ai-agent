using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using API.Controllers;
using Application;
using Application.AiModels;
using Domain;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class GoogleCloudVertexAiAgentService
    {
        private readonly ILogger<GoogleCloudVertexAiAgentService> _logger;
        private readonly IAiAgentRepository _aiAgentRepository;
        private readonly VertexImagen4UltraForImageGenerationAiAgentService _ultraService;
        private readonly VertexImagen4ForImageGenerationAiAgentService _normalService;
        private readonly VertexImagen4FastForImageGenerationAiAgentService _fastService;

        public GoogleCloudVertexAiAgentService(
            ILogger<GoogleCloudVertexAiAgentService> logger,
            IAiAgentRepository aiAgentRepository,
            VertexImagen4UltraForImageGenerationAiAgentService ultraService,
            VertexImagen4ForImageGenerationAiAgentService normalService,
            VertexImagen4FastForImageGenerationAiAgentService fastService)
        {
            _logger = logger;
            _aiAgentRepository = aiAgentRepository;
            _ultraService = ultraService;
            _normalService = normalService;
            _fastService = fastService;
        }

        public async Task<ChatResponse> ChatAsync(string aiAgentId, string modelId, string prompt, CancellationToken cancellationToken)
        {
            var agent = _aiAgentRepository.GetById(aiAgentId);
            if (agent == null)
            {
                throw new ConfigurationException("ConfigurationError", "VertexAI agent not found.");
            }

            if (!agent.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "VertexAI agent is disabled.");
            }

            if (string.IsNullOrWhiteSpace(agent.Configuration))
            {
                throw new ConfigurationException("ConfigurationError", "VertexAI agent configuration is missing.");
            }

            var config = JsonSerializer.Deserialize<AiAgentConfiguration>(agent.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (config == null || config.Models.Count == 0)
            {
                throw new ConfigurationException("ConfigurationError", "No models configured for VertexAI agent.");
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

            // Dispatch based on ModelName (or Type)
            // The user specified naming conventions like "Imagen 4 Ultra for Image Generation"
            
            if (selectedModel.ModelName.Contains("Ultra", StringComparison.OrdinalIgnoreCase))
            {
                return await _ultraService.GenerateImageAsync(prompt, config, selectedModel, cancellationToken);
            }
            else if (selectedModel.ModelName.Contains("Fast", StringComparison.OrdinalIgnoreCase))
            {
                return await _fastService.GenerateImageAsync(prompt, config, selectedModel, cancellationToken);
            }
            else
            {
                // Default to normal Imagen 4 if not Ultra or Fast
                return await _normalService.GenerateImageAsync(prompt, config, selectedModel, cancellationToken);
            }
        }
    }
}
