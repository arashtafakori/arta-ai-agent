using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using API.Controllers;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class GeminiAiAgentService
    {
        private readonly ILogger<GeminiAiAgentService> _logger;

        public GeminiAiAgentService(ILogger<GeminiAiAgentService> logger)
        {
            _logger = logger;
        }

        public List<string> GetModels()
        {
            return new List<string>
            {
                "models/gemini-3-pro-preview",
                "models/gemini-2.5-flash-preview-09-2025"
            };
        }

        public async Task<ChatResponse> ChatAsync(string model, string prompt)
        {
            _logger.LogInformation("Gemini Chat Request: Model={Model}, Prompt={Prompt}", model, prompt);

            // Mock response for now as we don't have actual API keys or integration details yet
            // In a real scenario, this would call the Gemini API
            
            await Task.Delay(500); // Simulate latency

            if (prompt.Contains("image", StringComparison.OrdinalIgnoreCase))
            {
                 return new ChatResponse
                {
                    Content = "https://picsum.photos/400/300", // Placeholder image
                    Type = ChatResponseType.Image
                };
            }
             if (prompt.Contains("audio", StringComparison.OrdinalIgnoreCase))
            {
                 return new ChatResponse
                {
                    Content = "https://www.soundhelix.com/examples/mp3/SoundHelix-Song-1.mp3", // Placeholder audio
                    Type = ChatResponseType.Audio
                };
            }

            return new ChatResponse
            {
                Content = $"Gemini ({model}) says: I received your message: \"{prompt}\". This is a mocked response.",
                Type = ChatResponseType.Text
            };
        }
    }
}
