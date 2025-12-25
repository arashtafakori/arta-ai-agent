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
    public class DeepseekAiProviderService : IAiProviderHttpService
    {
        private readonly ILogger<DeepseekAiProviderService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAiProviderRepository _aiProviderRepository;

        public DeepseekAiProviderService(
            ILogger<DeepseekAiProviderService> logger, 
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _aiProviderRepository = aiProviderRepository;
        }

        public bool IsMultimodal(string model)
        {
            // Deepseek models are text-only
            return false;
        }

        public async Task<PromptAnalysisResponse> AnalyzePromptAsync(string prompt, string model, string apiKey, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(2);
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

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

            var url = "https://api.deepseek.com/v1/chat/completions";

            var requestBody = new
            {
                model = model,
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = analysisPrompt
                    }
                },
                temperature = 0.1,
                max_tokens = 500,
                response_format = new { type = "json_object" }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized 
                    || response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    throw new ConfigurationException("ConfigurationError", "Invalid API key for Deepseek.");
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
                var choices = responseJson.RootElement.GetProperty("choices");

                if (choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() == 0)
                {
                    throw new Exception("No response choices from Deepseek API.");
                }

                var firstChoice = choices[0];
                var message = firstChoice.GetProperty("message");
                var analysisText = message.GetProperty("content").GetString() ?? "";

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
                if (responseJson.RootElement.TryGetProperty("usage", out var usage))
                {
                    if (usage.TryGetProperty("prompt_tokens", out var it)) analysis.InputTokens = it.GetInt32();
                    if (usage.TryGetProperty("completion_tokens", out var ot)) analysis.OutputTokens = ot.GetInt32();
                    if (usage.TryGetProperty("total_tokens", out var tt)) analysis.TotalTokens = tt.GetInt32();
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
                throw new ConfigurationException("ConfigurationError", "Deepseek provider not found.");
            }

            if (!provider.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "Deepseek provider is disabled.");
            }

            if (string.IsNullOrWhiteSpace(provider.Configuration))
            {
                throw new ConfigurationException("ConfigurationError", "Deepseek provider configuration is missing.");
            }

            var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (config == null || config.Models.Count == 0)
            {
                throw new ConfigurationException("ConfigurationError", "No models configured for Deepseek provider.");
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
            var modelIdentifier = selectedModel.ModelVersion; // Using ModelVersion as Identifier

            _logger.LogInformation("Deepseek Chat Request: Model={Model}, Prompt={Prompt}", modelIdentifier, userMessage);

            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new ConfigurationException("ConfigurationError", "API key is required for Deepseek.");
                }

                // First, analyze the prompt using AI to determine what type of response is needed
                var analysis = await AnalyzePromptAsync(userMessage, modelIdentifier, apiKey, cancellationToken);
                var isMultimodal = IsMultimodal(modelIdentifier);

                // Deepseek is text-only, so inform user if they request images/audio
                if (analysis.useImageModel || analysis.useAudioModel)
                {
                    var responseMessage = "I am a text-based model and cannot generate images or audio.";
                    if (!string.IsNullOrWhiteSpace(analysis.responseText))
                    {
                        responseMessage += $" {analysis.responseText}";
                    }
                    else
                    {
                        responseMessage += $" However, I can help you with text-based responses. Your request: {userMessage}";
                    }

                    throw new ConfigurationException("ConfigurationError", "Deepseek models are text-only and cannot generate images or audio.");
                }

                // If only text response is needed, return it directly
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

                // Get a text response from Deepseek
                var textResponse = await GetTextResponseAsync(modelIdentifier, systemMessage, userMessage, apiKey, cancellationToken);
                
                // Accumulate tokens from analysis and text response
                textResponse.InputTokens = (analysis.InputTokens ?? 0) + (textResponse.InputTokens ?? 0);
                textResponse.OutputTokens = (analysis.OutputTokens ?? 0) + (textResponse.OutputTokens ?? 0);
                textResponse.TotalTokens = (analysis.TotalTokens ?? 0) + (textResponse.TotalTokens ?? 0);
                
                return textResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Deepseek API");
                if (ex is ConfigurationException) throw;

                throw new Exception($"Failed to get response from Deepseek: {ex.Message}");
            }
        }

        public async Task<ChatResponse> GetTextResponseAsync(string model, string systemMessage, string userMessage, string apiKey, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(2);
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            var url = "https://api.deepseek.com/v1/chat/completions";

            var messages = new List<object>();
            if (!string.IsNullOrWhiteSpace(systemMessage))
            {
                messages.Add(new { role = "system", content = systemMessage });
            }
            messages.Add(new { role = "user", content = userMessage });

            var requestBody = new Dictionary<string, object>
            {
                { "model", model },
                { "messages", messages },
                { "temperature", 0.7 },
                { "max_tokens", 4096 }
            };
            
            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    throw new ConfigurationException("Invalid API key for Deepseek.", "Deepseek");
                }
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

            int? inputTokens = null;
            int? outputTokens = null;
            int? totalTokens = null;

            if (responseJson.RootElement.TryGetProperty("usage", out var usage))
            {
                if (usage.TryGetProperty("prompt_tokens", out var it)) inputTokens = it.GetInt32();
                if (usage.TryGetProperty("completion_tokens", out var ot)) outputTokens = ot.GetInt32();
                if (usage.TryGetProperty("total_tokens", out var tt)) totalTokens = tt.GetInt32();
            }

            return new ChatResponse
            {
                Content = responseText ?? "",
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
            _logger.LogInformation("Image generation requested for prompt: {Prompt}", prompt);
            return null;
        }

        public async Task<string?> GenerateAudioAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogInformation("Audio generation requested for prompt: {Prompt}", prompt);
            return null;
        }
    }
}
