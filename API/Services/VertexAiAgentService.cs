using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using API.Controllers; // For ChatResponse
using Application;
using Application.AiModels;
using Artasoft.Utils.Api;
using Domain;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class ConfigurationException : Exception
    {
        public string ErrorCode { get; }

        public ConfigurationException(string errorCode, string message) : base(message)
        {
            ErrorCode = errorCode;
        }
    }

    public class VertexAiAgentService
    {
        private readonly ILogger<VertexAiAgentService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IAiAgentRepository _aiAgentRepository;

        public VertexAiAgentService(
            ILogger<VertexAiAgentService> logger, 
            IHttpClientFactory httpClientFactory,
            IAiAgentRepository aiAgentRepository)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _aiAgentRepository = aiAgentRepository;
        }

        public async Task<ChatResponse> ChatAsync(string model, string prompt, string? apiKey = null)
        {
            // 1. Retrieve "GoogleCloud VertexAI" agent
            var vertexAiAgent = _aiAgentRepository.GetAll()
                .FirstOrDefault(a => a.Type == "Managed AI" && a.Name == "GoogleCloud VertexAI");

            if (vertexAiAgent == null)
            {
                // Using Artasoft.Utils.Api.ApiError
                throw new ConfigurationException("ConfigurationError", "GoogleCloud VertexAI agent not found.");
            }

            if (!vertexAiAgent.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "GoogleCloud VertexAI agent is disabled.");
            }

            // Parse VertexAI agent configuration
            if (string.IsNullOrWhiteSpace(vertexAiAgent.Configuration))
            {
                throw new ConfigurationException("ConfigurationError", "GoogleCloud VertexAI agent configuration is missing.");
            }
            
            var vertexAiConfig = JsonSerializer.Deserialize<AiAgentConfiguration>(vertexAiAgent.Configuration, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (vertexAiConfig == null || vertexAiConfig.Models.Count == 0)
            {
                throw new ConfigurationException("ConfigurationError", "No models configured for GoogleCloud VertexAI agent.");
            }

            // Select the first enabled model
            var selectedModel = vertexAiConfig.Models.FirstOrDefault(m => m.IsEnabled);
            if (selectedModel == null)
            {
                throw new ConfigurationException("ConfigurationError", "No enabled models found for GoogleCloud VertexAI agent.");
            }

            // 2. Retrieve "GoogleCloud Project" agent
            var googleProjectAgent = _aiAgentRepository.GetAll()
                .FirstOrDefault(a => a.Type == "Managed AI" && a.Name == "GoogleCloud Project");

            if (googleProjectAgent == null)
            {
                throw new ConfigurationException("ConfigurationError", "GoogleCloud Project agent not found.");
            }

            if (!googleProjectAgent.IsEnabled)
            {
                throw new ConfigurationException("ConfigurationError", "GoogleCloud Project agent is disabled.");
            }

            // 3. Parse and Validate GoogleCloud Project Configuration
            string? projectId = null;
            string? location = null;
            string? serviceAccountJsonPath = null;

            try
            {
                // Configuration can be null or empty string
                if (string.IsNullOrWhiteSpace(googleProjectAgent.Configuration))
                {
                    throw new Exception("Empty configuration");
                }

                using var doc = JsonDocument.Parse(googleProjectAgent.Configuration);
                var root = doc.RootElement;
                
                if (root.TryGetProperty("projectId", out var pId)) projectId = pId.GetString();
                if (root.TryGetProperty("location", out var loc)) location = loc.GetString();
                
                if (root.TryGetProperty("serviceAccount", out var serviceAccount) && 
                    serviceAccount.TryGetProperty("jsonPath", out var jsonPath))
                {
                    serviceAccountJsonPath = jsonPath.GetString();
                }
            }
            catch (Exception)
            {
                throw new ConfigurationException("ConfigurationError", "Invalid GoogleCloud Project configuration format.");
            }

            if (string.IsNullOrWhiteSpace(projectId) || 
                string.IsNullOrWhiteSpace(location) || 
                string.IsNullOrWhiteSpace(serviceAccountJsonPath))
            {
                throw new ConfigurationException("ConfigurationError", "GoogleCloud Project configuration is incomplete. projectId, location, and serviceAccount.jsonPath are required.");
            }

            // 4. Call GenerateImageAsync
            return await GenerateImageAsync(selectedModel.Identifier!, prompt, projectId, location, serviceAccountJsonPath, selectedModel.ApiParameters);
        }

        private async Task<ChatResponse> GenerateImageAsync(string model, string prompt, string projectId, string location, string serviceAccountJsonPath, Dictionary<string, object>? apiParameters)
        {
            _logger.LogInformation("Generating image with Vertex AI: Model={Model}, Prompt={Prompt}, Project={Project}", model, prompt, projectId);

            // Get Access Token using Service Account
            string accessToken;
            try
            {
                if (!File.Exists(serviceAccountJsonPath))
                {
                     // Try relative path from base directory if absolute path fails
                     var relativePath = Path.Combine(AppContext.BaseDirectory, serviceAccountJsonPath);
                     if (File.Exists(relativePath))
                     {
                         serviceAccountJsonPath = relativePath;
                     }
                     else
                     {
                         // Try removing "./" if present
                         if (serviceAccountJsonPath.StartsWith("./"))
                         {
                             relativePath = Path.Combine(AppContext.BaseDirectory, serviceAccountJsonPath.Substring(2));
                             if (File.Exists(relativePath))
                             {
                                 serviceAccountJsonPath = relativePath;
                             }
                         }
                     }
                }

                if (!File.Exists(serviceAccountJsonPath))
                {
                    throw new ConfigurationException("ConfigurationError", $"Service account key file not found at: {serviceAccountJsonPath}");
                }

                GoogleCredential credential;
                using (var stream = new FileStream(serviceAccountJsonPath, FileMode.Open, FileAccess.Read))
                {
                    credential = GoogleCredential.FromStream(stream)
                        .CreateScoped("https://www.googleapis.com/auth/cloud-platform");
                }
                
                accessToken = await credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
            }
            catch (Exception ex) when (!(ex is ConfigurationException))
            {
                _logger.LogError(ex, "Failed to obtain OAuth2 token from service account.");
                throw new ConfigurationException("ConfigurationError", $"Authentication failed: {ex.Message}");
            }

            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromMinutes(5); // Image generation can take time

                // Prepare Model ID
                var modelId = string.IsNullOrWhiteSpace(model) ? "imagegeneration@006" : model;
                if (modelId.StartsWith("models/", StringComparison.OrdinalIgnoreCase))
                {
                    modelId = modelId.Substring(7);
                }

                // Vertex AI Imagen API endpoint
                var url = $"https://{location}-aiplatform.googleapis.com/v1/projects/{projectId}/locations/{location}/publishers/google/models/{modelId}:predict";

                // Base parameters
                var parameters = new Dictionary<string, object>
                {
                    { "sampleCount", 1 },
                    { "aspectRatio", "1:1" },
                    { "personGeneration", "allow_adult" }
                };

                // Merge API parameters from configuration
                if (apiParameters != null)
                {
                    foreach (var param in apiParameters)
                    {
                        parameters[param.Key] = param.Value;
                    }
                }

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

                var response = await httpClient.PostAsync(url, content);
                var responseContent = await response.Content.ReadAsStringAsync();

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
                                ImageUrls = new List<string> { imageDataUrl }
                            };
                        }
                    }
                }

                throw new Exception("No valid image data found in Vertex AI response.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Vertex AI Imagen API");
                // If it's already an ApiError, rethrow, otherwise wrap or generic error
                if (ex is ConfigurationException) throw;
                
                throw new ConfigurationException("GenerationError", $"Failed to generate image: {ex.Message}");
            }
        }
    }
}
