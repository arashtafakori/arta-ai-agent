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
    public class GeminiAiAgentService
    {
        private readonly ILogger<GeminiAiAgentService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public GeminiAiAgentService(ILogger<GeminiAiAgentService> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public List<string> GetModels()
        {
            return new List<string>
            {
                "models/gemini-3-pro-preview",
                "models/gemini-2.5-flash-preview-09-2025"
            };
        }

        public bool IsMultimodal(string model)
        {
            // Gemini models support multimodal inputs/outputs
            return model.Contains("gemini", StringComparison.OrdinalIgnoreCase);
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
            _logger.LogInformation("Gemini Chat Request: Model={Model}, Prompt={Prompt}", model, prompt);

            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new Exception("API key is required for Gemini.");
                }

                var needsImage = PromptNeedsImage(prompt);
                var needsAudio = PromptNeedsAudio(prompt);
                var isMultimodal = IsMultimodal(model);

                // If prompt needs image/audio but model is not multimodal, inform user
                if ((needsImage || needsAudio) && !isMultimodal)
                {
                    return new ChatResponse
                    {
                        Content = $"The model {model} does not support generating images or audio. Please use a multimodal Gemini model like gemini-1.5-pro or gemini-1.5-flash.",
                        Type = ChatResponseType.Text,
                        ErrorMessage = "Model does not support multimodal outputs"
                    };
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(2);

                // Strip "models/" prefix if present (model names may include it for display purposes)
                var modelId = model.StartsWith("models/", StringComparison.OrdinalIgnoreCase) 
                    ? model.Substring(7) 
                    : model;

                // Gemini API endpoint
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{modelId}:generateContent?key={apiKey}";

                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = prompt }
                            }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = 0.7,
                        topK = 40,
                        topP = 0.95,
                        maxOutputTokens = 8192
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Gemini API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                    throw new Exception($"Gemini API error: {response.StatusCode} - {responseContent}");
                }

                var responseJson = JsonDocument.Parse(responseContent);
                var candidates = responseJson.RootElement.GetProperty("candidates");

                if (candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() == 0)
                {
                    throw new Exception("No response candidates from Gemini API.");
                }

                var firstCandidate = candidates[0];
                var parts = firstCandidate.GetProperty("content").GetProperty("parts");

                var textContent = new StringBuilder();
                var imageUrls = new List<string>();
                var audioUrls = new List<string>();

                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var textElement))
                    {
                        var text = textElement.GetString();
                        if (!string.IsNullOrEmpty(text))
                        {
                            textContent.Append(text);
                        }
                    }
                    // Note: Gemini API doesn't directly return image/audio URLs in the response
                    // Images/audio would need to be generated using specialized endpoints or models
                    // For now, we'll check if the response mentions images/audio and handle accordingly
                }

                var responseText = textContent.ToString();

                // Check if response mentions images or audio that we should handle
                // In a real implementation, you might use Gemini's image generation capabilities
                // or integrate with other services for image/audio generation
                if (needsImage && isMultimodal)
                {
                    // Gemini can describe images but generating them requires different approach
                    // For now, we'll return the text response and note that image generation
                    // would require additional implementation
                    return new ChatResponse
                    {
                        Content = responseText ?? "",
                        Type = ChatResponseType.Text,
                        ImageUrls = imageUrls.Any() ? imageUrls : null
                    };
                }

                if (needsAudio && isMultimodal)
                {
                    return new ChatResponse
                    {
                        Content = responseText ?? "",
                        Type = ChatResponseType.Text,
                        AudioUrls = audioUrls.Any() ? audioUrls : null
                    };
                }

                return new ChatResponse
                {
                    Content = responseText ?? "",
                    Type = ChatResponseType.Text
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini API");
                throw new Exception($"Failed to get response from Gemini: {ex.Message}");
            }
        }
    }
}
