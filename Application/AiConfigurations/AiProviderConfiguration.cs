using Artasoft.Utils.Domain;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Application.AiConfigurations
{
    public class AiProviderConfiguration
    {
        [JsonPropertyName("promptBased")]
        public bool PromptBased { get; set; }

        [JsonPropertyName("useEnabledFallbackImageModelIfNeeded")]
        public bool UseEnabledFallbackImageModelIfNeeded { get; set; }

        [JsonPropertyName("useEnabledFallbackAudioModelIfNeeded")]
        public bool UseEnabledFallbackAudioModelIfNeeded { get; set; }

        [JsonPropertyName("apiKey")]
        public string? ApiKey { get; set; }

        [JsonPropertyName("basedOnApiKey")]
        public bool BasedOnApiKey { get; set; }

        [JsonPropertyName("googleCloudProjectServiceId")]
        public string? GoogleCloudProjectServiceId { get; set; }

        [JsonPropertyName("projectId")]
        public string? ProjectId { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("serviceAccount")]
        public ServiceAccountConfiguration? ServiceAccount { get; set; }

        [JsonPropertyName("models")]
        public List<ModelEntry> Models { get; set; } = new();

        [JsonPropertyName("voices")]
        public List<VoiceEntry> Voices { get; set; } = new();
    }

    public class ServiceAccountConfiguration
    {
        [JsonPropertyName("jsonPath")]
        public string? JsonPath { get; set; }
    }

    public class ModelEntry
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = NanoId.NewNanoId();

        [JsonPropertyName("modelType")]
        public string ModelType { get; set; } = default!;

        [JsonPropertyName("modelName")]
        public string ModelName { get; set; } = default!;

        [JsonPropertyName("modelVersion")]
        public string ModelVersion { get; set; } = default!;

        [JsonPropertyName("modelId")]
        public string? ModelId { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("isEnabled")]
        public bool IsEnabled { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }
    }

    public class VoiceEntry
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = NanoId.NewNanoId();

        [JsonPropertyName("language")]
        public string Language { get; set; } = default!;

        [JsonPropertyName("voiceType")]
        public string VoiceType { get; set; } = default!;

        [JsonPropertyName("languageCode")]
        public string LanguageCode { get; set; } = default!;

        [JsonPropertyName("voiceName")]
        public string VoiceName { get; set; } = default!;

        [JsonPropertyName("ssmlGender")]
        public string SsmlGender { get; set; } = default!;

        [JsonPropertyName("isEnabled")]
        public bool IsEnabled { get; set; }

        [JsonPropertyName("order")]
        public int Order { get; set; }
    }
}
