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

        public ChatController(
            GeminiAiProviderService geminiService, 
            DeepseekAiProviderService deepseekService,
            GoogleCloudVertexAiProviderService vertexAiService,
            GoogleCloudTextToSpeechAiProviderService textToSpeechService,
            AiProviderService aiProviderService)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
            _vertexAiService = vertexAiService;
            _textToSpeechService = textToSpeechService;
            _aiProviderService = aiProviderService;
        }

        [HttpGet("configuration/{agentId}")]
        public IActionResult GetConfiguration(string agentId)
        {
            var agent = _aiProviderService.GetById(agentId);
            
            if (agent == null)
            {
                return NotFound($"Agent with ID {agentId} not found.");
            }
            
            return Ok(new 
            { 
                agent.Id, 
                agent.Name, 
                agent.Provider, 
                Configuration = agent.Configuration 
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
                // Get the AI agent
                var provider = _aiProviderService.GetById(request.AiProviderId);
                
                if (provider == null)
                {
                    return BadRequest($"Unknown agent ID: {request.AiProviderId}");
                }

                if (!provider.IsEnabled)
                {
                    return BadRequest($"Agent {provider.Name} is disabled.");
                }

                ChatResponse response;
                if (string.Equals(provider.Provider, AiProviderServices.Gemini, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _geminiService.ChatAsync(request.AiProviderId, request.ModelId, request.Prompt, cancellationToken);
                }
                else if (string.Equals(provider.Provider, AiProviderServices.Deepseek, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _deepseekService.ChatAsync(request.AiProviderId, request.ModelId, request.Prompt, cancellationToken);
                }
                else if (string.Equals(provider.Provider, AiProviderServices.GoogleCloudVertexAI, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _vertexAiService.ChatAsync(request.AiProviderId, request.ModelId, request.Prompt, cancellationToken);
                }
                else if (string.Equals(provider.Provider, AiProviderServices.GoogleCloudTextToSpeech, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _textToSpeechService.ChatAsync(request.AiProviderId, request.ModelId, request.Prompt, cancellationToken);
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
                    agentId = request.AiProviderId 
                });
            }
            catch (Exception ex)
            {
                // In a real app, we might want to map specific exceptions to status codes
                // But for now, we return 500 with the message as requested (handled on frontend or shown as error)
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class PromptAnalysisResponse
    {
        public string responseText { get; set; } = string.Empty;
        public bool useImageModel { get; set; }
        public bool useAudioModel { get; set; }
    }
}
