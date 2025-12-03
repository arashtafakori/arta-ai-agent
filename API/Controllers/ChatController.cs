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
        private readonly GeminiAiAgentService _geminiService;
        private readonly DeepseekAiAgentService _deepseekService;
        private readonly GoogleCloudVertexAiAgentService _vertexAiService;
        private readonly GoogleCloudTextToSpeechAiAgentService _textToSpeechService;
        private readonly AiAgentService _aiAgentService;

        public ChatController(
            GeminiAiAgentService geminiService, 
            DeepseekAiAgentService deepseekService,
            GoogleCloudVertexAiAgentService vertexAiService,
            GoogleCloudTextToSpeechAiAgentService textToSpeechService,
            AiAgentService aiAgentService)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
            _vertexAiService = vertexAiService;
            _textToSpeechService = textToSpeechService;
            _aiAgentService = aiAgentService;
        }

        [HttpGet("configuration/{agentId}")]
        public IActionResult GetConfiguration(string agentId)
        {
            var agent = _aiAgentService.GetById(agentId);
            
            if (agent == null)
            {
                return NotFound($"Agent with ID {agentId} not found.");
            }
            
            return Ok(new 
            { 
                agent.Id, 
                agent.Name, 
                agent.Service, 
                Configuration = agent.Configuration 
            });
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.AiAgentId) || string.IsNullOrWhiteSpace(request.ModelId))
            {
                return BadRequest("Invalid request. AiAgentId and ModelId are required.");
            }

            try 
            {
                // Get the AI agent
                var agent = _aiAgentService.GetById(request.AiAgentId);
                
                if (agent == null)
                {
                    return BadRequest($"Unknown agent ID: {request.AiAgentId}");
                }

                if (!agent.IsEnabled)
                {
                    return BadRequest($"Agent {agent.Name} is disabled.");
                }

                ChatResponse response;
                if (string.Equals(agent.Service, AiAgentServices.Gemini, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _geminiService.ChatAsync(request.AiAgentId, request.ModelId, request.Prompt, cancellationToken);
                }
                else if (string.Equals(agent.Service, AiAgentServices.Deepseek, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _deepseekService.ChatAsync(request.AiAgentId, request.ModelId, request.Prompt, cancellationToken);
                }
                else if (string.Equals(agent.Service, AiAgentServices.GoogleCloudVertexAI, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _vertexAiService.ChatAsync(request.AiAgentId, request.ModelId, request.Prompt, cancellationToken);
                }
                else if (string.Equals(agent.Service, AiAgentServices.GoogleCloudTextToSpeech, StringComparison.OrdinalIgnoreCase))
                {
                    response = await _textToSpeechService.ChatAsync(request.AiAgentId, request.ModelId, request.Prompt, cancellationToken);
                }
                else
                {
                    return BadRequest($"Unsupported agent service: {agent.Service}");
                }

                return Ok(response);
            }
            catch (ConfigurationException ex)
            {
                return BadRequest(new 
                { 
                    type = "ConfigurationError", 
                    message = ex.Message, 
                    agentId = request.AiAgentId 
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
