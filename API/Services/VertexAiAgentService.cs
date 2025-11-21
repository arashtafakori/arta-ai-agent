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
    public class VertexAiAgentService
    {
        private readonly ILogger<VertexAiAgentService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public VertexAiAgentService(ILogger<VertexAiAgentService> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public List<string> GetModels()
        {
            return new List<string>
            {
                "imagegeneration@006",  // Latest Imagen 3 model
                "imagegeneration@005",  // Imagen 3 alternative
                "imagegeneration@002"  // Imagen 2 fallback
            };
        }

        public bool IsMultimodal(string model)
        {
            // Vertex AI Imagen models are image generation models
            return true;
        }

        public async Task<ChatResponse> ChatAsync(string model, string prompt, string apiKey)
        {
            _logger.LogInformation("Vertex AI Imagen Request: Model={Model}, Prompt={Prompt}", model, prompt);

            try
            {
                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    throw new Exception("API key is required for Vertex AI.");
                }

                // Extract project ID and location from environment or use defaults
                var projectId = Environment.GetEnvironmentVariable("GOOGLE_CLOUD_PROJECT_ID") ?? "your-project-id";
                var location = Environment.GetEnvironmentVariable("GOOGLE_CLOUD_LOCATION") ?? "us-central1";

                // Use the provided model or default to latest
                var modelId = string.IsNullOrWhiteSpace(model) ? "imagegeneration@006" : model;
                // Remove "models/" prefix if present
                if (modelId.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                {
                    modelId = modelId.Substring(7);
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(5); // Image generation can take time

                // Vertex AI Imagen API endpoint
                var url = $"https://{location}-aiplatform.googleapis.com/v1/projects/{projectId}/locations/{location}/publishers/google/models/{modelId}:predict";

                // Try using API key first (may work if API key restrictions allow Vertex AI)
                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);

                var requestBody = new
                {
                    instances = new[]
                    {
                        new
                        {
                            prompt = prompt
                        }
                    },
                    parameters = new
                    {
                        sampleCount = 1,
                        aspectRatio = "1:1",
                        negativePrompt = "",
                        safetyFilterLevel = "block_some",
                        personGeneration = "allow_all"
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
                    _logger.LogError("Vertex AI Imagen API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                    throw new Exception($"Vertex AI Imagen API error: {response.StatusCode} - {responseContent}");
                }

                var responseJson = JsonDocument.Parse(responseContent);
                
                // Check for errors in response
                if (responseJson.RootElement.TryGetProperty("error", out var errorElement))
                {
                    var errorMessage = errorElement.TryGetProperty("message", out var msg) ? msg.GetString() : "Unknown error";
                    _logger.LogError("Vertex AI API returned error: {Error}", errorMessage);
                    throw new Exception($"Vertex AI API error: {errorMessage}");
                }

                var predictions = responseJson.RootElement.GetProperty("predictions");

                if (predictions.ValueKind != JsonValueKind.Array || predictions.GetArrayLength() == 0)
                {
                    throw new Exception("No image predictions returned from Vertex AI Imagen API.");
                }

                var firstPrediction = predictions[0];
                var base64Image = firstPrediction.GetProperty("bytesBase64Encoded").GetString();

                if (string.IsNullOrEmpty(base64Image))
                {
                    throw new Exception("Empty image data returned from Vertex AI Imagen API.");
                }

                // Convert base64 to data URL for frontend display
                var imageDataUrl = $"data:image/png;base64,{base64Image}";

                _logger.LogInformation("Image generated successfully");

                return new ChatResponse
                {
                    Content = $"Generated image for: {prompt}",
                    Type = ChatResponseType.Image,
                    ImageUrls = new List<string> { imageDataUrl }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Vertex AI Imagen API");
                throw new Exception($"Failed to generate image: {ex.Message}");
            }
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

