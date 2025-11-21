using API.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application;
using System.Text.Json;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly GeminiAiAgentService _geminiService;
        private readonly DeepseekAiAgentService _deepseekService;
        private readonly VertexAiAgentService _vertexAiService;
        private readonly TextToSpeechAiAgentService _textToSpeechService;
        private readonly AiAgentService _aiAgentService;

        public ChatController(
            GeminiAiAgentService geminiService, 
            DeepseekAiAgentService deepseekService,
            VertexAiAgentService vertexAiService,
            TextToSpeechAiAgentService textToSpeechService,
            AiAgentService aiAgentService)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
            _vertexAiService = vertexAiService;
            _textToSpeechService = textToSpeechService;
            _aiAgentService = aiAgentService;
        }

        [HttpGet("models/{agentName}")]
        public IActionResult GetModels(string agentName)
        {
            if (string.Equals(agentName, "Gemini", StringComparison.OrdinalIgnoreCase))
            {
                return Ok(_geminiService.GetModels());
            }
            else if (string.Equals(agentName, "Deepseek", StringComparison.OrdinalIgnoreCase))
            {
                return Ok(_deepseekService.GetModels());
            }
            else if (string.Equals(agentName, "Google, Vertex AI", StringComparison.OrdinalIgnoreCase) 
                || string.Equals(agentName, "Vertex AI", StringComparison.OrdinalIgnoreCase))
            {
                return Ok(_vertexAiService.GetModels());
            }
            else if (string.Equals(agentName, "Google, Text-to-Speech AI", StringComparison.OrdinalIgnoreCase)
                || string.Equals(agentName, "Text-to-Speech AI", StringComparison.OrdinalIgnoreCase)
                || string.Equals(agentName, "TextToSpeech", StringComparison.OrdinalIgnoreCase))
            {
                return Ok(_textToSpeechService.GetModels());
            }
            
            return BadRequest($"Unknown agent: {agentName}");
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.AgentName))
            {
                return BadRequest("Invalid request.");
            }

            try 
            {
                // Get the AI agent to retrieve API key
                var agent = _aiAgentService.List().FirstOrDefault(a => 
                    string.Equals(a.Name, request.AgentName, StringComparison.OrdinalIgnoreCase));
                
                if (agent == null)
                {
                    return BadRequest($"Unknown agent: {request.AgentName}");
                }

                if (!agent.IsEnabled)
                {
                    return BadRequest($"Agent {request.AgentName} is disabled.");
                }

                // Extract apiKey from Configuration JSON
                string? apiKey = null;
                if (!string.IsNullOrWhiteSpace(agent.Configuration))
                {
                    try
                    {
                        var config = JsonDocument.Parse(agent.Configuration);
                        if (config.RootElement.TryGetProperty("apiKey", out var apiKeyProp))
                        {
                            apiKey = apiKeyProp.GetString();
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    return BadRequest($"API key is not configured for agent {request.AgentName}.");
                }

                ChatResponse response;
                if (string.Equals(request.AgentName, "Gemini", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(request.AgentName, "Google, Gemini", StringComparison.OrdinalIgnoreCase))
                {
                    response = await _geminiService.ChatAsync(request.ModelName, request.Prompt, apiKey);
                }
                else if (string.Equals(request.AgentName, "Deepseek", StringComparison.OrdinalIgnoreCase))
                {
                    response = await _deepseekService.ChatAsync(request.ModelName, request.Prompt, apiKey);
                }
                else if (string.Equals(request.AgentName, "Google, Vertex AI", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(request.AgentName, "Vertex AI", StringComparison.OrdinalIgnoreCase))
                {
                    response = await _vertexAiService.ChatAsync(request.ModelName, request.Prompt, apiKey);
                }
                else if (string.Equals(request.AgentName, "Google, Text-to-Speech AI", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(request.AgentName, "Text-to-Speech AI", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(request.AgentName, "TextToSpeech", StringComparison.OrdinalIgnoreCase))
                {
                    response = await _textToSpeechService.ChatAsync(request.ModelName, request.Prompt, apiKey);
                }
                else
                {
                    return BadRequest($"Unknown agent: {request.AgentName}");
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                // In a real app, we might want to map specific exceptions to status codes
                // But for now, we return 500 with the message as requested (handled on frontend or shown as error)
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class ChatRequest
    {
        public string AgentName { get; set; }
        public string ModelName { get; set; }
        public string Prompt { get; set; }
    }

    public class ChatResponse
    {
        public string Content { get; set; }
        public ChatResponseType Type { get; set; }
        public List<string>? ImageUrls { get; set; }
        public List<string>? AudioUrls { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public enum ChatResponseType
    {
        Text,
        Image,
        Audio
    }

    public class PromptAnalysisResponse
    {
        public string responseText { get; set; } = string.Empty;
        public bool useImageModel { get; set; }
        public bool useAudioModel { get; set; }
    }
}
