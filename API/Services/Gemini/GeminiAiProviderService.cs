using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using API.Controllers;
using Application;
using Application.AiConfigurations;
using Domain;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class GeminiAiProviderService : IAiProviderHttpService
    {
        private readonly ILogger<GeminiAiProviderService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAiProviderRepository _aiProviderRepository;

        public GeminiAiProviderService(
            ILogger<GeminiAiProviderService> logger, 
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _aiProviderRepository = aiProviderRepository;
        }

        public bool IsMultimodal(string model)
        {
            // Gemini models support multimodal inputs/outputs
            return model.Contains("gemini", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<PromptAnalysisResponse> AnalyzePromptAsync(string prompt, string model, string apiKey, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(2);

            // Strip "models/" prefix if present
            var modelId = model.StartsWith("models/", StringComparison.OrdinalIgnoreCase) 
                ? model.Substring(7) 
                : model;

            // Use the provided model for analysis
            var analysisModelId = modelId;

            var analysisPrompt = $@"Analyze the following user prompt and determine what type of response is needed. 
Respond ONLY with a valid JSON object in this exact format (no markdown, no code blocks, just raw JSON):
{{
  ""responseText"": ""a brief text response or explanation if needed, empty string if not needed"",
  ""useImageModel"": true/false,
  ""useAudioModel"": true/false
}}

User prompt: {prompt}

Determine:
- useImageModel: true if the user wants to generate, create, draw, or visualize an image/picture/photo
- useAudioModel: true if the user wants to generate, create, or produce audio/sound/voice/speech
- responseText: provide a brief text response if the user needs explanation or if neither image nor audio is needed, otherwise empty string";

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{analysisModelId}:generateContent?key={apiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = analysisPrompt }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    topK = 1,
                    topP = 0.1,
                    maxOutputTokens = 500,
                    responseMimeType = "application/json"
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    throw new ConfigurationException("Invalid API key for Gemini.", "Gemini");
                }
                _logger.LogWarning("Failed to analyze prompt, falling back to text response. Error: {Error}", responseContent);
                return new PromptAnalysisResponse
                {
                    responseText = prompt,
                    useImageModel = false,
                    useAudioModel = false
                };
            }

            try
            {
                var responseJson = JsonDocument.Parse(responseContent);
                var candidates = responseJson.RootElement.GetProperty("candidates");

                if (candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() == 0)
                {
                    throw new Exception("No response candidates from Gemini API.");
                }

                var firstCandidate = candidates[0];
                var parts = firstCandidate.GetProperty("content").GetProperty("parts");
                var textContent = new StringBuilder();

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
                }

                var analysisText = textContent.ToString().Trim();
                
                // Try to extract JSON from the response (in case it's wrapped in markdown or has extra text)
                var jsonMatch = Regex.Match(analysisText, @"\{[^{}]*(?:\{[^{}]*\}[^{}]*)*\}", RegexOptions.Singleline);
                if (jsonMatch.Success)
                {
                    analysisText = jsonMatch.Value;
                }

                var analysis = JsonSerializer.Deserialize<PromptAnalysisResponse>(analysisText, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (analysis == null)
                {
                    throw new Exception("Failed to parse analysis response");
                }

                // Capture tokens from analysis call
                if (responseJson.RootElement.TryGetProperty("usageMetadata", out var usage))
                {
                    if (usage.TryGetProperty("promptTokenCount", out var it)) analysis.InputTokens = it.GetInt32();
                    if (usage.TryGetProperty("candidatesTokenCount", out var ot)) analysis.OutputTokens = ot.GetInt32();
                    if (usage.TryGetProperty("totalTokenCount", out var tt)) analysis.TotalTokens = tt.GetInt32();
                }

                return analysis;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse prompt analysis, falling back to text response");
                return new PromptAnalysisResponse
                {
                    responseText = prompt,
                    useImageModel = false,
                    useAudioModel = false
                };
            }
        }

        public async Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, CancellationToken cancellationToken)
        {
            var provider = _aiProviderRepository.GetById(aiProviderId);
            if (provider == null)
            {
                throw new ConfigurationException("ConfigurationError", "Gemini provider not found.");
            }

            if (!provider.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "Gemini provider is disabled.");
            }

            if (string.IsNullOrWhiteSpace(provider.Configuration))
            {
                throw new ConfigurationException("ConfigurationError", "Gemini provider configuration is missing.");
            }

            var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (config == null || config.Models.Count == 0)
            {
                throw new ConfigurationException("ConfigurationError", "No models configured for Gemini provider.");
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

            var apiKey = config.ApiKey;
            var modelIdentifier = selectedModel.ModelVersion; // mapped from modelVersion

            _logger.LogInformation("Gemini Chat Request: Model={Model}, Prompt={Prompt}", modelIdentifier, userMessage);

            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new ConfigurationException("ConfigurationError", "API key is required for Gemini.");
                }

                // First, analyze the prompt using AI to determine what type of response is needed
                var analysis = await AnalyzePromptAsync(userMessage, modelIdentifier, apiKey, cancellationToken);
                var isMultimodal = IsMultimodal(modelIdentifier);

                // If prompt needs image/audio but model is not multimodal, inform user
                if ((analysis.useImageModel || analysis.useAudioModel) && !isMultimodal)
                {
                    throw new ConfigurationException("ConfigurationError", $"The model {selectedModel.ModelName} does not support generating images or audio. Please use a multimodal Gemini model.");
                }

                // If only text response is needed, return it directly
                if (!analysis.useImageModel && !analysis.useAudioModel)
                {
                    if (!string.IsNullOrWhiteSpace(analysis.responseText))
                    {
                        return new ChatResponse
                        {
                            Content = analysis.responseText,
                            Type = ChatResponseType.Text,
                            InputTokens = analysis.InputTokens,
                            OutputTokens = analysis.OutputTokens,
                            TotalTokens = analysis.TotalTokens
                        };
                    }
                    // If responseText is empty but no image/audio needed, get a text response
                    var textResponse = await GetTextResponseAsync(modelIdentifier, systemMessage, userMessage, apiKey, cancellationToken);
                    
                    // Accumulate tokens from analysis and text response
                    textResponse.InputTokens = (analysis.InputTokens ?? 0) + (textResponse.InputTokens ?? 0);
                    textResponse.OutputTokens = (analysis.OutputTokens ?? 0) + (textResponse.OutputTokens ?? 0);
                    textResponse.TotalTokens = (analysis.TotalTokens ?? 0) + (textResponse.TotalTokens ?? 0);
                    
                    return textResponse;
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(2);

                // Strip "models/" prefix if present
                var normalizedModelId = modelIdentifier.StartsWith("models/", StringComparison.OrdinalIgnoreCase) 
                    ? modelIdentifier.Substring(7) 
                    : modelIdentifier;

                var imageUrls = new List<string>();
                var audioUrls = new List<string>();
                var responseText = analysis.responseText ?? "";

                // Handle image generation
                if (analysis.useImageModel && isMultimodal)
                {
                    try
                    {
                        var imageResult = await GenerateImageAsync(userMessage, apiKey, cancellationToken);
                        if (!string.IsNullOrEmpty(imageResult))
                        {
                            imageUrls.Add(imageResult);
                        }
                        else
                        {
                            responseText = string.IsNullOrEmpty(responseText) 
                                ? "I understand you want an image, but image generation is not currently available. Please use a provider that supports image generation." 
                                : responseText;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Image generation failed");
                        responseText = string.IsNullOrEmpty(responseText) 
                            ? "I understand you want an image, but image generation failed. Please try again or use a different provider."
                            : responseText;
                    }
                }

                // Handle audio generation
                if (analysis.useAudioModel && isMultimodal)
                {
                    try
                    {
                        var audioResult = await GenerateAudioAsync(userMessage, apiKey, cancellationToken);
                        if (!string.IsNullOrEmpty(audioResult))
                        {
                            audioUrls.Add(audioResult);
                        }
                        else
                        {
                            responseText = string.IsNullOrEmpty(responseText) 
                                ? "I understand you want audio, but audio generation is not currently available. Please use a provider that supports audio generation."
                                : responseText;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Audio generation failed");
                        responseText = string.IsNullOrEmpty(responseText) 
                            ? "I understand you want audio, but audio generation failed. Please try again or use a different provider."
                            : responseText;
                    }
                }

                // Determine response type
                var responseType = ChatResponseType.Text;
                if (imageUrls.Any())
                {
                    responseType = ChatResponseType.Image;
                }
                else if (audioUrls.Any())
                {
                    responseType = ChatResponseType.Audio;
                }

                return new ChatResponse
                {
                    Content = responseText,
                    Type = responseType,
                    ImageUrls = imageUrls.Any() ? imageUrls : null,
                    AudioUrls = audioUrls.Any() ? audioUrls : null,
                    InputTokens = analysis.InputTokens,
                    OutputTokens = analysis.OutputTokens,
                    TotalTokens = analysis.TotalTokens
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini API");
                if (ex is ConfigurationException) throw;
                throw new Exception($"Failed to get response from Gemini: {ex.Message}");
            }
        }

        public async Task<ChatResponse> GetTextResponseAsync(string model, string systemMessage, string userMessage, string apiKey, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(2);

            var modelId = model.StartsWith("models/", StringComparison.OrdinalIgnoreCase) 
                ? model.Substring(7) 
                : model;

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{modelId}:generateContent?key={apiKey}";

            var generationConfig = new Dictionary<string, object>
            {
                { "temperature", 0.7 },
                { "topK", 40 },
                { "topP", 0.95 },
                { "maxOutputTokens", 8192 }
            };

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new { text = userMessage }
                        }
                    }
                },
                system_instruction = string.IsNullOrWhiteSpace(systemMessage) ? null : new
                {
                    parts = new[]
                    {
                        new { text = systemMessage }
                    }
                },
                generationConfig = generationConfig
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    throw new ConfigurationException("Invalid API key for Gemini.", "Gemini");
                }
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
            }

            int? inputTokens = null;
            int? outputTokens = null;
            int? totalTokens = null;

            if (responseJson.RootElement.TryGetProperty("usageMetadata", out var usage))
            {
                if (usage.TryGetProperty("promptTokenCount", out var it)) inputTokens = it.GetInt32();
                if (usage.TryGetProperty("candidatesTokenCount", out var ot)) outputTokens = ot.GetInt32();
                if (usage.TryGetProperty("totalTokenCount", out var tt)) totalTokens = tt.GetInt32();
            }

            return new ChatResponse
            {
                Content = textContent.ToString(),
                Type = ChatResponseType.Text,
                InputTokens = inputTokens,
                OutputTokens = outputTokens,
                TotalTokens = totalTokens,
                RawResponse = responseContent,
                RawRequest = json
            };
        }

        public async Task<string?> GenerateImageAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Note: Gemini doesn't have a built-in image generation API
            // This would need to integrate with Imagen API or another image generation provider
            // For now, return null to indicate image generation is not available
            _logger.LogInformation("Image generation requested for prompt: {Prompt}", prompt);
            return null;
        }

        public async Task<string?> GenerateAudioAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Note: Gemini doesn't have a built-in audio generation API
            // This would need to integrate with Text-to-Speech API or another audio generation provider
            // For now, return null to indicate audio generation is not available
            _logger.LogInformation("Audio generation requested for prompt: {Prompt}", prompt);
            return null;
        }
    }
}
