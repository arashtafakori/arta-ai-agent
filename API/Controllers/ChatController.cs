using API.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly GeminiAiAgentService _geminiService;
        private readonly DeepseekAiAgentService _deepseekService;

        public ChatController(GeminiAiAgentService geminiService, DeepseekAiAgentService deepseekService)
        {
            _geminiService = geminiService;
            _deepseekService = deepseekService;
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
                ChatResponse response;
                if (string.Equals(request.AgentName, "Gemini", StringComparison.OrdinalIgnoreCase))
                {
                    response = await _geminiService.ChatAsync(request.ModelName, request.Prompt);
                }
                else if (string.Equals(request.AgentName, "Deepseek", StringComparison.OrdinalIgnoreCase))
                {
                    response = await _deepseekService.ChatAsync(request.ModelName, request.Prompt);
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
    }

    public enum ChatResponseType
    {
        Text,
        Image,
        Audio
    }
}
