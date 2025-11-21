using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using API.Controllers;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class DeepseekAiAgentService
    {
        private readonly ILogger<DeepseekAiAgentService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public DeepseekAiAgentService(ILogger<DeepseekAiAgentService> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public List<string> GetModels()
        {
            return new List<string>
            {
                "deepseek-chat",
                "deepseek-reasoner"
            };
        }

        public bool IsMultimodal(string model)
        {
            // Deepseek models are text-only
            return false;
        }

        private bool PromptNeedsImage(string prompt)
        {
            var keywords = new[] { "image", "picture", "photo", "draw", "generate image", "create image", "show me", "visualize" };
            return keywords.Any(k => prompt.Contains(k, StringComparison.OrdinalIgnoreCase));
        }

        private bool PromptNeedsAudio(string prompt)
        {
            var keywords = new[] { "audio", "sound", "voice", "speak", "say", "generate audio", "create audio", "play" };
            return keywords.Any(k => prompt.Contains(k, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<ChatResponse> ChatAsync(string model, string prompt, string apiKey)
        {
            _logger.LogInformation("Deepseek Chat Request: Model={Model}, Prompt={Prompt}", model, prompt);

            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new Exception("API key is required for Deepseek.");
                }

                var needsImage = PromptNeedsImage(prompt);
                var needsAudio = PromptNeedsAudio(prompt);
                var isMultimodal = IsMultimodal(model);

                // Deepseek is text-only, so inform user if they request images/audio
                if (needsImage || needsAudio)
                {
                    return new ChatResponse
                    {
                        Content = $"I am a text-based model and cannot generate images or audio. However, I can help you with text-based responses. Your request: {prompt}",
                        Type = ChatResponseType.Text,
                        ErrorMessage = "Deepseek models are text-only and cannot generate images or audio"
                    };
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(2);
                httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                // Deepseek API endpoint
                var url = "https://api.deepseek.com/v1/chat/completions";

                var requestBody = new
                {
                    model = model,
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = prompt
                        }
                    },
                    temperature = 0.7,
                    max_tokens = 4096
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Deepseek API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                    throw new Exception($"Deepseek API error: {response.StatusCode} - {responseContent}");
                }

                var responseJson = JsonDocument.Parse(responseContent);
                var choices = responseJson.RootElement.GetProperty("choices");

                if (choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() == 0)
                {
                    throw new Exception("No response choices from Deepseek API.");
                }

                var firstChoice = choices[0];
                var message = firstChoice.GetProperty("message");
                var responseText = message.GetProperty("content").GetString() ?? "";

                return new ChatResponse
                {
                    Content = responseText ?? "",
                    Type = ChatResponseType.Text
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Deepseek API");
                throw new Exception($"Failed to get response from Deepseek: {ex.Message}");
            }
        }
    }
}
