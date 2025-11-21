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
    public class TextToSpeechAiAgentService
    {
        private readonly ILogger<TextToSpeechAiAgentService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public TextToSpeechAiAgentService(ILogger<TextToSpeechAiAgentService> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public List<string> GetModels()
        {
            return new List<string>
            {
                "en-US-Neural2-D",      // Latest Neural2 voices
                "en-US-Neural2-F",
                "en-US-Neural2-J",
                "en-US-Studio-M",        // Studio voices (premium)
                "en-US-Studio-O",
                "en-US-Wavenet-D",       // Wavenet voices (high quality)
                "en-US-Wavenet-F"
            };
        }

        public bool IsMultimodal(string model)
        {
            // Text-to-Speech models are audio generation models
            return true;
        }

        public async Task<ChatResponse> ChatAsync(string model, string prompt, string apiKey)
        {
            _logger.LogInformation("Text-to-Speech Request: Model={Model}, Prompt={Prompt}", model, prompt);

            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new Exception("API key is required for Text-to-Speech.");
                }

                // Use the provided model or default to a good quality voice
                var voiceName = string.IsNullOrWhiteSpace(model) ? "en-US-Neural2-D" : model;
                // Remove "models/" prefix if present
                if (voiceName.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                {
                    voiceName = voiceName.Substring(7);
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(2);

                // Google Cloud Text-to-Speech API endpoint
                var url = "https://texttospeech.googleapis.com/v1/text:synthesize";

                // Try using API key first
                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);

                var requestBody = new
                {
                    input = new
                    {
                        text = prompt
                    },
                    voice = new
                    {
                        languageCode = ExtractLanguageCode(voiceName),
                        name = voiceName,
                        ssmlGender = "NEUTRAL"
                    },
                    audioConfig = new
                    {
                        audioEncoding = "MP3",
                        speakingRate = 1.0,
                        pitch = 0.0,
                        volumeGainDb = 0.0
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();

                // If API key doesn't work (401), try OAuth2 token
                if (!response.IsSuccessStatusCode && response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    _logger.LogInformation("API key authentication failed, trying OAuth2 token");
                    var accessToken = await GetOAuth2TokenFromApiKeyAsync(apiKey);
                    if (!string.IsNullOrEmpty(accessToken))
                    {
                        httpClient.DefaultRequestHeaders.Clear();
                        httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                        response = await httpClient.PostAsync(url, content);
                        responseContent = await response.Content.ReadAsStringAsync();
                    }
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Text-to-Speech API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                    throw new Exception($"Text-to-Speech API error: {response.StatusCode} - {responseContent}");
                }

                var responseJson = JsonDocument.Parse(responseContent);
                
                // Check for errors in response
                if (responseJson.RootElement.TryGetProperty("error", out var errorElement))
                {
                    var errorMessage = errorElement.TryGetProperty("message", out var msg) ? msg.GetString() : "Unknown error";
                    _logger.LogError("Text-to-Speech API returned error: {Error}", errorMessage);
                    throw new Exception($"Text-to-Speech API error: {errorMessage}");
                }

                var audioContent = responseJson.RootElement.GetProperty("audioContent").GetString();

                if (string.IsNullOrEmpty(audioContent))
                {
                    throw new Exception("Empty audio data returned from Text-to-Speech API.");
                }

                // Convert base64 to data URL for frontend display
                var audioDataUrl = $"data:audio/mp3;base64,{audioContent}";

                _logger.LogInformation("Audio generated successfully");

                return new ChatResponse
                {
                    Content = $"Generated audio for: {prompt}",
                    Type = ChatResponseType.Audio,
                    AudioUrls = new List<string> { audioDataUrl }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Text-to-Speech API");
                throw new Exception($"Failed to generate audio: {ex.Message}");
            }
        }

        private string ExtractLanguageCode(string voiceName)
        {
            // Extract language code from voice name (e.g., "en-US-Neural2-D" -> "en-US")
            var parts = voiceName.Split('-');
            if (parts.Length >= 2)
            {
                return $"{parts[0]}-{parts[1]}";
            }
            return "en-US"; // Default fallback
        }

        private async Task<string?> GetOAuth2TokenFromApiKeyAsync(string apiKey)
        {
            // Note: API keys cannot be directly converted to OAuth2 tokens
            // This method would need service account credentials
            // For now, return null to indicate OAuth2 is not available
            // Users should configure service account JSON separately if API key doesn't work
            
            var serviceAccountPath = Environment.GetEnvironmentVariable("GOOGLE_SERVICE_ACCOUNT_JSON_PATH");
            if (!string.IsNullOrEmpty(serviceAccountPath) && System.IO.File.Exists(serviceAccountPath))
            {
                // If you have Google.Cloud.Auth package installed:
                // var credential = GoogleCredential.FromFile(serviceAccountPath)
                //     .CreateScoped("https://www.googleapis.com/auth/cloud-platform");
                // return await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            }

            return null;
        }
    }
}

