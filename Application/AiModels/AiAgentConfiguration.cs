using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Application.AiModels
{
    public class AiAgentConfiguration
    {
        [JsonPropertyName("promptBased")]
        public bool PromptBased { get; set; }

        [JsonPropertyName("modals")]
        public List<string> Modals { get; set; } = new();

        [JsonPropertyName("useEnabledFallbackImageModelIfNeeded")]
        public bool UseEnabledFallbackImageModelIfNeeded { get; set; }

        [JsonPropertyName("useEnabledFallbackAudioModelIfNeeded")]
        public bool UseEnabledFallbackAudioModelIfNeeded { get; set; }

        [JsonPropertyName("apiKey")]
        public string? ApiKey { get; set; }

        [JsonPropertyName("models")]
        public List<ModelEntry> Models { get; set; } = new();

        [JsonPropertyName("voices")]
        public List<VoiceEntry> Voices { get; set; } = new();
    }

    public class ModelEntry
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = default!;

        [JsonPropertyName("identifier")]
        public string? Identifier { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("api_parameters")]
        public Dictionary<string, object>? ApiParameters { get; set; }

        [JsonPropertyName("isEnabled")]
        public bool IsEnabled { get; set; }
    }

    public class VoiceEntry
    {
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
    }
}
