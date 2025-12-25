using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using API.Controllers;
using Application;
using Application.AiConfigurations;
using Domain;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class GoogleCloudTextToSpeechAiProviderService : IAiProviderHttpService
    {
        private readonly ILogger<GoogleCloudTextToSpeechAiProviderService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAiProviderRepository _aiProviderRepository;

        public GoogleCloudTextToSpeechAiProviderService(
            ILogger<GoogleCloudTextToSpeechAiProviderService> logger, 
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _aiProviderRepository = aiProviderRepository;
        }

        public bool IsMultimodal(string model)
        {
            // Text-to-Speech models are audio generation models
            return true;
        }

        public async Task<ChatResponse> ChatAsync(string aiProviderId, string voiceId, string systemMessage, string userMessage, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var provider = _aiProviderRepository.GetById(aiProviderId);
            if (provider == null) throw new ConfigurationException("ConfigurationError", "TextToSpeech provider not found.");
            if (!provider.IsEnabled) throw new ConfigurationException("ConfigurationError", "TextToSpeech provider is disabled.");
            if (string.IsNullOrWhiteSpace(provider.Configuration)) throw new ConfigurationException("ConfigurationError", "TextToSpeech provider configuration is missing.");

            var config = JsonSerializer.Deserialize<AiProviderConfiguration>(provider.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (config == null || config.Voices.Count == 0) throw new ConfigurationException("ConfigurationError", "No voices configured for TextToSpeech provider.");

            var selectedVoice = config.Voices.FirstOrDefault(v => v.Id == voiceId);
            if (selectedVoice == null) throw new ConfigurationException("ConfigurationError", "Selected voice not found.");
            if (!selectedVoice.IsEnabled) throw new ConfigurationException("ConfigurationError", "Selected voice is disabled.");

            string? accessToken = null;
            string? apiKey = null;

            if (config.BasedOnApiKey)
            {
                apiKey = config.ApiKey;
                if (string.IsNullOrWhiteSpace(apiKey))
                    throw new ConfigurationException("ConfigurationError", "API Key is required.");
            }
            else
            {
                if (string.IsNullOrWhiteSpace(config.GoogleCloudProjectServiceId))
                     throw new ConfigurationException("ConfigurationError", "Google Cloud Project Provider ID is required.");

                var googleProjectProvider = _aiProviderRepository.GetById(config.GoogleCloudProjectServiceId);
                if (googleProjectProvider == null) throw new ConfigurationException("ConfigurationError", "GoogleCloud Project provider not found.");
                if (!googleProjectProvider.IsEnabled) throw new ConfigurationException("ConfigurationError", "GoogleCloud Project provider is disabled.");
                if (string.IsNullOrWhiteSpace(googleProjectProvider.Configuration)) throw new ConfigurationException("ConfigurationError", "GoogleCloud Project provider configuration is missing.");

                var projectConfig = JsonSerializer.Deserialize<AiProviderConfiguration>(googleProjectProvider.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (projectConfig == null) throw new ConfigurationException("ConfigurationError", "Invalid Google Cloud Project configuration.");

                var serviceAccountJsonPath = projectConfig.ServiceAccount?.JsonPath;
                if (string.IsNullOrWhiteSpace(serviceAccountJsonPath)) throw new ConfigurationException("ConfigurationError", "GoogleCloud Project configuration is incomplete. serviceAccount.jsonPath is required.");
                
                accessToken = await GetOAuth2Token(serviceAccountJsonPath);
            }

            var combinedPrompt = string.IsNullOrWhiteSpace(systemMessage) 
                ? userMessage 
                : $"{systemMessage}\n\n{userMessage}";
            
            _logger.LogInformation("Text-to-Speech Request: Voice={Voice}, Prompt={Prompt}", selectedVoice.VoiceName, combinedPrompt);

            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(2);
                
                if (accessToken != null)
                {
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                }

                var url = "https://texttospeech.googleapis.com/v1/text:synthesize";
                if (apiKey != null)
                {
                    url += $"?key={apiKey}";
                }

                var requestBody = new
                {
                    input = new { text = combinedPrompt },
                    voice = new
                    {
                        languageCode = selectedVoice.LanguageCode,
                        name = selectedVoice.VoiceName,
                        ssmlGender = selectedVoice.SsmlGender
                    },
                    audioConfig = new
                    {
                        audioEncoding = "MP3"
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(url, content, cancellationToken);
                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Text-to-Speech API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                    throw new Exception($"Text-to-Speech API error: {response.StatusCode} - {responseContent}");
                }

                var responseJson = JsonDocument.Parse(responseContent);
                var audioContent = responseJson.RootElement.GetProperty("audioContent").GetString();

                if (string.IsNullOrEmpty(audioContent))
                {
                    throw new Exception("Empty audio data returned from Text-to-Speech API.");
                }

                var audioDataUrl = $"data:audio/mp3;base64,{audioContent}";

                return new ChatResponse
                {
                    Content = $"Generated audio for: {combinedPrompt}",
                    Type = ChatResponseType.Audio,
                    AudioUrls = new List<string> { audioDataUrl },
                    RawResponse = responseContent,
                    RawRequest = json
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Text-to-Speech API");
                if (ex is ConfigurationException) throw;
                throw new Exception($"Failed to generate audio: {ex.Message}");
            }
        }

        public async Task<ChatResponse> GetTextResponseAsync(string model, string systemMessage, string userMessage, string apiKey, CancellationToken cancellationToken)
        {
            // Text-to-Speech service doesn't support text response directly in a chat context, 
            // but we can simulate it or just return a message.
            return new ChatResponse
            {
                Content = "This is a Text-to-Speech service. Please use it for audio generation.",
                Type = ChatResponseType.Text
            };
        }

        /*
        public async Task<PromptAnalysisResponse> AnalyzePromptAsync(string prompt, string model, string apiKey, CancellationToken cancellationToken)
        {
            // For TTS, we always want audio
            return new PromptAnalysisResponse
            {
                responseText = "",
                useImageModel = false,
                useAudioModel = true
            };
        }
        */

        public async Task<string?> GenerateImageAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            return null;
        }

        public async Task<string?> GenerateAudioAsync(string prompt, string apiKey, CancellationToken cancellationToken)
        {
            // This would require more context (voice selection, etc.) 
            // but for the interface we'll just return null if called this way without full ChatAsync context
            return null;
        }

        private async Task<string> GetOAuth2Token(string serviceAccountJsonPath)
        {
            try
            {
                GoogleCredential credential;

                // Support both filesystem paths and HTTP/HTTPS URLs (from Media service).
                if (serviceAccountJsonPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    serviceAccountJsonPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    var originalUri = new Uri(serviceAccountJsonPath);
                    var mediaBaseUrl = Environment.GetEnvironmentVariable("MEDIA_SERVICE_URL");
                    string effectiveUrl;

                    if (!string.IsNullOrWhiteSpace(mediaBaseUrl))
                    {
                        var baseUri = new Uri(mediaBaseUrl.TrimEnd('/'));
                        effectiveUrl = new Uri(baseUri, originalUri.PathAndQuery).ToString();
                    }
                    else
                    {
                        // Fallback to the original absolute URL (useful for local non-Docker runs).
                        effectiveUrl = serviceAccountJsonPath;
                    }

                    var httpClient = _httpClientFactory.CreateClient();
                    using var response = await httpClient.GetAsync(effectiveUrl);
                    response.EnsureSuccessStatusCode();

                    await using var stream = await response.Content.ReadAsStreamAsync();
                    credential = GoogleCredential.FromStream(stream)
                        .CreateScoped("https://www.googleapis.com/auth/cloud-platform");
                }
                else
                {
                    if (!File.Exists(serviceAccountJsonPath))
                    {
                         var relativePath = Path.Combine(AppContext.BaseDirectory, serviceAccountJsonPath);
                         if (File.Exists(relativePath)) serviceAccountJsonPath = relativePath;
                         else if (serviceAccountJsonPath.StartsWith("./"))
                         {
                             relativePath = Path.Combine(AppContext.BaseDirectory, serviceAccountJsonPath.Substring(2));
                             if (File.Exists(relativePath)) serviceAccountJsonPath = relativePath;
                         }
                    }

                    if (!File.Exists(serviceAccountJsonPath))
                    {
                        throw new ConfigurationException("ConfigurationError", $"Provider account key file not found at: {serviceAccountJsonPath}");
                    }

                    using var fileStream = new FileStream(serviceAccountJsonPath, FileMode.Open, FileAccess.Read);
                    credential = GoogleCredential.FromStream(fileStream)
                        .CreateScoped("https://www.googleapis.com/auth/cloud-platform");
                }
                
                return await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            }
            catch (Exception ex) when (!(ex is ConfigurationException))
            {
                _logger.LogError(ex, "Failed to obtain OAuth2 token from service account.");
                throw new ConfigurationException("ConfigurationError", $"Authentication failed: {ex.Message}");
            }
        }
    }
}


