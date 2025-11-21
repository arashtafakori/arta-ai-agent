using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using API.Controllers;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class DeepseekAiAgentService
    {
        private readonly ILogger<DeepseekAiAgentService> _logger;

        public DeepseekAiAgentService(ILogger<DeepseekAiAgentService> logger)
        {
            _logger = logger;
        }

        public List<string> GetModels()
        {
            return new List<string>
            {
                "deepseek-chat",
                "deepseek-reasoner"
            };
        }

        public async Task<ChatResponse> ChatAsync(string model, string prompt)
        {
            _logger.LogInformation("Deepseek Chat Request: Model={Model}, Prompt={Prompt}", model, prompt);

             // Deepseek is text-only based on typical usage, but we'll handle it generally
             // Mock response
            await Task.Delay(500);

            if (prompt.Contains("image", StringComparison.OrdinalIgnoreCase) || prompt.Contains("audio", StringComparison.OrdinalIgnoreCase))
            {
                 return new ChatResponse
                {
                    Content = "I am a text-based model and cannot generate images or audio.",
                    Type = ChatResponseType.Text
                };
            }

            return new ChatResponse
            {
                Content = $"Deepseek ({model}) says: I received your message: \"{prompt}\". This is a mocked response.",
                Type = ChatResponseType.Text
            };
        }
    }
}
