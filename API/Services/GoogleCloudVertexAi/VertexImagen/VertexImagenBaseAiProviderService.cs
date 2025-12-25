using System;
using System.Collections.Generic;
using System.IO;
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
using Google.Apis.Util.Store;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public abstract class VertexImagenBaseAiProviderService
    {
        protected readonly ILogger _logger;
        protected readonly IHttpClientFactory _httpClientFactory;
        protected readonly IAiProviderRepository _aiProviderRepository;

        protected VertexImagenBaseAiProviderService(
            ILogger logger,
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _aiProviderRepository = aiProviderRepository;
        }

        public async Task<ChatResponse> GenerateImageAsync(
            string prompt,
            AiProviderConfiguration config,
            ModelEntry model,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? accessToken = null;
            string? projectId = null;
            string? location = null;

            // We always need a Google Cloud Project provider for Vertex Imagen to resolve
            // the Project ID and Location, regardless of whether we authenticate via
            // API key or OAuth2 provider account.
            if (string.IsNullOrWhiteSpace(config.GoogleCloudProjectServiceId))
                throw new ConfigurationException("ConfigurationError", "Google Cloud Project Provider ID is required for Vertex AI Imagen.");

            var projectProvider = _aiProviderRepository.GetById(config.GoogleCloudProjectServiceId);
            if (projectProvider == null)
                throw new ConfigurationException("ConfigurationError", "Google Cloud Project Provider not found.");

            if (!projectProvider.IsEnabled)
                throw new ConfigurationException("ConfigurationError", "Google Cloud Project Provider is disabled.");

            var projectConfig = JsonSerializer.Deserialize<AiProviderConfiguration>(projectProvider.Configuration!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (projectConfig == null)
                throw new ConfigurationException("ConfigurationError", "Invalid Google Cloud Project configuration.");

            projectId = projectConfig.ProjectId;
            location = projectConfig.Location;

            if (string.IsNullOrWhiteSpace(projectId) || string.IsNullOrWhiteSpace(location))
                throw new ConfigurationException("ConfigurationError", "Project ID and Location are required in the Google Cloud Project provider.");

            // NOTE:
            // The Vertex AI PredictionService (aiplatform.googleapis.com) does NOT support
            // API key authentication. It requires OAuth2 credentials that assert a principal.
            // Therefore, even if config.BasedOnApiKey is true, we still authenticate using
            // the provider account from the Google Cloud Project provider.
            if (config.BasedOnApiKey && !string.IsNullOrWhiteSpace(config.ApiKey))
            {
                _logger.LogWarning("Vertex AI Imagen does not support API key authentication. Falling back to OAuth2 provider account credentials.");
            }

            var serviceAccountJsonPath = projectConfig.ServiceAccount?.JsonPath;

            if (string.IsNullOrWhiteSpace(serviceAccountJsonPath))
                throw new ConfigurationException("ConfigurationError", "Provider Account JSON path is required in the Google Cloud Project provider for Vertex AI Imagen.");

            accessToken = await GetAccessTokenAsync(serviceAccountJsonPath);

            return await GenerateImageInternalAsync(prompt, projectId!, location!, accessToken, model, cancellationToken);
        }

        private async Task<string> GetAccessTokenAsync(string serviceAccountJsonPath)
        {
            try
            {
                GoogleCredential credential;

                // If the jsonPath is an HTTP/HTTPS URL, fetch the provider account JSON over HTTP.
                if (serviceAccountJsonPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    serviceAccountJsonPath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    // Re-map localhost URLs to the internal MEDIA_SERVICE_URL when running in Docker.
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
                    // File-system based resolution (original behaviour).
                    if (!File.Exists(serviceAccountJsonPath))
                    {
                        var relativePath = Path.Combine(AppContext.BaseDirectory, serviceAccountJsonPath);
                        if (File.Exists(relativePath))
                        {
                            serviceAccountJsonPath = relativePath;
                        }
                        else if (serviceAccountJsonPath.StartsWith("./"))
                        {
                            relativePath = Path.Combine(AppContext.BaseDirectory, serviceAccountJsonPath.Substring(2));
                            if (File.Exists(relativePath))
                            {
                                serviceAccountJsonPath = relativePath;
                            }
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
                _logger.LogError(ex, "Failed to obtain OAuth2 token from provider account.");
                throw new ConfigurationException("ConfigurationError", $"Authentication failed: {ex.Message}");
            }
        }

        protected virtual async Task<ChatResponse> GenerateImageInternalAsync(
            string prompt,
            string projectId,
            string location,
            string accessToken,
            ModelEntry model,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(5);

            var modelId = model.ModelId; // Use ModelId from config
            if (string.IsNullOrWhiteSpace(modelId))
            {
                 // Fallback or error
                 throw new ConfigurationException("ConfigurationError", "Model ID is required.");
            }

            if (modelId.StartsWith("publishers/google/models/", StringComparison.OrdinalIgnoreCase))
            {
                modelId = modelId.Substring("publishers/google/models/".Length);
            }
            // Also handle if it's just the ID or has other prefixes

            var url = $"https://{location}-aiplatform.googleapis.com/v1/projects/{projectId}/locations/{location}/publishers/google/models/{modelId}:predict";

            var parameters = new Dictionary<string, object>
            {
                { "sampleCount", 1 },
                // { "aspectRatio", "1:1" }, // Optional, maybe let model decide or config?
                { "personGeneration", "allow_adult" }
            };

            // You might want to pull parameters from model.ApiParameters if we kept it?
            // The user said "it does not need 'api_parameters' field" for Gemini/Deepseek.
            // For VertexAI, they said "it does not need 'api_parameters' field".
            // So I won't use it.

            var requestBody = new
            {
                instances = new[]
                {
                    new { prompt = prompt }
                },
                parameters = parameters
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Vertex AI API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
                if (response.StatusCode == System.Net.HttpStatusCode.BadRequest && 
                   (responseContent.Contains("sensitive words") || responseContent.Contains("safety filter")))
                {
                     throw new ConfigurationException("SafetyError", "The prompt was blocked by safety filters. Please try a different prompt.");
                }
                throw new Exception($"Vertex AI API error: {response.StatusCode} - {responseContent}");
            }

            using var responseJson = JsonDocument.Parse(responseContent);
            
            if (responseJson.RootElement.TryGetProperty("predictions", out var predictions) && 
                predictions.ValueKind == JsonValueKind.Array && 
                predictions.GetArrayLength() > 0)
            {
                var firstPrediction = predictions[0];
                if (firstPrediction.TryGetProperty("bytesBase64Encoded", out var bytesProp))
                {
                    var base64Image = bytesProp.GetString();
                    if (!string.IsNullOrEmpty(base64Image))
                    {
                        var imageDataUrl = $"data:image/png;base64,{base64Image}";
                        return new ChatResponse
                        {
                            Content = $"Generated image for: {prompt}",
                            Type = ChatResponseType.Image,
                            ImageUrls = new List<string> { imageDataUrl },
                            RawResponse = responseContent,
                            RawRequest = json
                        };
                    }
                }
            }

            throw new Exception("No valid image data found in Vertex AI response.");
        }
    }
}

