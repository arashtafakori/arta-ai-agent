using Application.Actions;
using Domain;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Infrastructure.InMemory
{
    public class InMemoryActionActivityRepository : IActionActivityRepository
    {
        private readonly List<ActionActivity> _activities = new List<ActionActivity>();

        public Task<ActionActivity?> GetByIdAsync(string id)
        {
            return Task.FromResult(_activities.FirstOrDefault(a => a.Id == id));
        }

        public Task<IEnumerable<ActionActivity>> GetByActionIdAsync(string actionId)
        {
            return Task.FromResult(_activities.Where(a => a.ActionId == actionId).AsEnumerable());
        }

        public Task<IEnumerable<ActionActivity>> GetByChatOptionIdAsync(string chatOptionId)
        {
            var matches = _activities.Where(a => string.Equals(ExtractSetupField(a.Setup, "ChatOptionId"), chatOptionId));
            return Task.FromResult(matches.AsEnumerable());
        }

        public Task<IEnumerable<ActionActivity>> GetByConversationProfileIdAsync(string conversationProfileId)
        {
            var matches = _activities.Where(a => string.Equals(ExtractSetupField(a.Setup, "ConversationProfileId"), conversationProfileId));
            return Task.FromResult(matches.AsEnumerable());
        }

        public Task AddAsync(ActionActivity activity)
        {
            _activities.Add(activity);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ActionActivity activity)
        {
            var existing = _activities.FirstOrDefault(a => a.Id == activity.Id);
            if (existing != null)
            {
                _activities.Remove(existing);
                _activities.Add(activity);
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            var existing = _activities.FirstOrDefault(a => a.Id == id);
            if (existing != null)
            {
                _activities.Remove(existing);
            }
            return Task.CompletedTask;
        }

        private static string? ExtractSetupField(string? setupJson, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(setupJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(setupJson);
                if (TryGetProperty(doc.RootElement, fieldName, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }

                if (!TryGetProperty(doc.RootElement, "objects", out var objects) || objects.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                foreach (var item in objects.EnumerateArray())
                {
                    var extracted = ExtractFromObject(item, fieldName);
                    if (!string.IsNullOrEmpty(extracted)) return extracted;
                }
            }
            catch
            {
                // Ignore parsing errors for in-memory filtering
            }
            return null;
        }

        private static string? ExtractFromObject(JsonElement element, string fieldName)
        {
            if (TryGetProperty(element, "properties", out var properties) && properties.ValueKind == JsonValueKind.Object)
            {
                if (TryGetProperty(properties, "mml", out var mml) && mml.ValueKind == JsonValueKind.Object)
                {
                    var enabledValue = ReadBool(mml, "enabled");
                    if (enabledValue == true &&
                        TryGetProperty(mml, "configuration", out var configuration) &&
                        configuration.ValueKind == JsonValueKind.Object)
                    {
                        if (string.Equals(fieldName, "ChatOptionId", System.StringComparison.OrdinalIgnoreCase))
                        {
                            if (TryGetProperty(configuration, "chatOption", out var chatOption) && chatOption.ValueKind == JsonValueKind.Object)
                            {
                                return ReadString(chatOption, "chatOptionId", "ChatOptionId");
                            }
                        }
                        if (string.Equals(fieldName, "ConversationProfileId", System.StringComparison.OrdinalIgnoreCase))
                        {
                            if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                                conversationProfile.ValueKind == JsonValueKind.Object)
                            {
                                return ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                            }
                        }
                    }
                }
            }

            if (TryGetProperty(element, "children", out var children) && children.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in children.EnumerateArray())
                {
                    var extracted = ExtractFromObject(child, fieldName);
                    if (!string.IsNullOrEmpty(extracted)) return extracted;
                }
            }

            return null;
        }

        private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
            value = default;
            return false;
        }

        private static string? ReadString(JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
            return null;
        }

        private static bool? ReadBool(JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.True)
                {
                    return true;
                }
                if (TryGetProperty(element, name, out var falseValue) && falseValue.ValueKind == JsonValueKind.False)
                {
                    return false;
                }
            }
            return null;
        }
    }
}

