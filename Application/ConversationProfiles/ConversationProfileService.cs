using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Application.Actions;
using Artasoft.Utils.Application;
using Domain;
using Microsoft.Extensions.Localization;

namespace Application
{
    public class ConversationProfileService
    {
        private const string EntityName = "ConversationProfile";

        private readonly IConversationProfileRepository _profiles;
        private readonly IActionActivityRepository _activityRepository;
        private readonly Chat.IChatRepository _chatRepository;
        private readonly IChronicleClient _chronicleClient;
        private readonly IStringLocalizer<SharedResources> _localizer;
        private readonly ICurrentUserService _currentUserService;

        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public ConversationProfileService(
            IConversationProfileRepository profiles,
            IActionActivityRepository activityRepository,
            Chat.IChatRepository chatRepository,
            IChronicleClient chronicleClient,
            IStringLocalizer<SharedResources> localizer,
            ICurrentUserService currentUserService)
        {
            _profiles = profiles;
            _activityRepository = activityRepository;
            _chatRepository = chatRepository;
            _chronicleClient = chronicleClient;
            _localizer = localizer;
            _currentUserService = currentUserService;
        }

        public IEnumerable<ConversationProfile> ListRaw() => _profiles.GetAll();

        public ConversationProfile GetById(string id, bool throwIfNotFound = false)
        {
            var profile = _profiles.GetById(id);
            if (profile == null && throwIfNotFound)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);
            return profile!;
        }

        public ConversationProfile CreateBase(string userId, string? name = null, string? description = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            // Generate a default name if not provided
            var profileName = name ?? $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";

            // Check uniqueness for the name
            CheckNameUniqueness(profileName);

            var profile = ConversationProfile.CreateBase(_currentUserService.Profile ?? string.Empty, userId, profileName, enabled: true, description: description);
            _profiles.Add(profile);

            var json = SerializeSnapshot(profile);
            var actionMessage = MapActionToMessage(ConversationProfileChangeType.Created);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        public async Task<ConversationProfile> UpdateBase(string id, bool? isEnabled, string? userId, string? name = null, string? description = null)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            // Check name uniqueness if name is being updated
            if (name != null && name != profile.Name)
            {
                CheckNameUniqueness(name, excludeId: profile.Id);
            }

            // Save previous state for change tracking
            var previousProfile = new ConversationProfile(
                profile.Id,
                profile.Profile,
                profile.UserId,
                profile.Name,
                profile.Enabled,
                profile.PayloadJson,
                profile.Description,
                profile.UpdatedAt
            );

            profile.UpdateBase(userId, name, isEnabled, description);
            _profiles.Update(profile);

            var json = SerializeSnapshot(profile);
            var actionMessage = MapActionToMessage(ConversationProfileChangeType.BaseUpdated, previousProfile, profile);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            await SynchronizeActivitiesAsync(profile);
            await SynchronizeChatsAsync(profile);

            return profile;
        }

        public async Task<ConversationProfile> UpdatePayload(string id, string payloadJson, string actionMessage)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            // Parse and clean the payload JSON
            JsonObject root = ParseToObject(payloadJson);

            // Extract name from JSON if present
            string? nameToUpdate = null;
            if (root.TryGetPropertyValue("name", out var nameNode))
            {
                nameToUpdate = nameNode?.ToString();
            }
            else if (root["general"] is JsonObject general && general.TryGetPropertyValue("name", out var generalNameNode))
            {
                nameToUpdate = generalNameNode?.ToString();
            }

            // Extract enabled from JSON if present
            bool? enabledToUpdate = null;
            if (root["enabled"] != null && 
                (root["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.True || 
                 root["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.False))
            {
                enabledToUpdate = root["enabled"]!.GetValue<bool>();
            }
            else if (root["general"] is JsonObject general2 && general2["enabled"] != null &&
                     (general2["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.True || 
                      general2["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.False))
            {
                enabledToUpdate = general2["enabled"]!.GetValue<bool>();
            }

            // Check name uniqueness if name is being updated
            if (nameToUpdate != null && nameToUpdate != profile.Name)
            {
                CheckNameUniqueness(nameToUpdate, excludeId: profile.Id);
            }

            // Extract description if present
            string? descriptionToUpdate = null;
            bool descriptionFound = false;
            if (root.TryGetPropertyValue("description", out var descriptionNode) && 
                descriptionNode != null && 
                descriptionNode.GetValueKind() == System.Text.Json.JsonValueKind.String)
            {
                descriptionToUpdate = descriptionNode.GetValue<string>();
                descriptionFound = true;
            }
            else if (root["general"] is JsonObject general && 
                     general.TryGetPropertyValue("description", out var descriptionNodeGeneral) && 
                     descriptionNodeGeneral != null && 
                     descriptionNodeGeneral.GetValueKind() == System.Text.Json.JsonValueKind.String)
            {
                descriptionToUpdate = descriptionNodeGeneral.GetValue<string>();
                descriptionFound = true;
                // We should also remove it from general so it doesn't stay there
                general.Remove("description");
            }

            // Remove id, userId, updatedAt, name, enabled, description from payload JSON if present
            // These fields should only come from ConversationProfile entity metadata
            root.Remove("id");
            root.Remove("userId");
            root.Remove("updatedAt");
            root.Remove("name");
            root.Remove("enabled");
            root.Remove("description");

            var cleanedPayloadJson = root.ToJsonString(_jsonOptions);
            
            // Update entity
            // Use UpdateBase for extracted fields
            if (nameToUpdate != null || enabledToUpdate != null || descriptionFound)
            {
                profile.UpdateBase(null, nameToUpdate, enabledToUpdate, descriptionToUpdate);
            }

            profile.UpdatePayload(cleanedPayloadJson);
            _profiles.Update(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            await SynchronizeActivitiesAsync(profile);
            await SynchronizeChatsAsync(profile);

            return profile;
        }

        private async System.Threading.Tasks.Task SynchronizeActivitiesAsync(ConversationProfile profile)
        {
            var activities = await _activityRepository.GetByConversationProfileIdAsync(profile.Id);
            foreach (var activity in activities)
            {
                if (string.IsNullOrEmpty(activity.CachedPreferences)) continue;

                try
                {
                    var root = JsonNode.Parse(activity.CachedPreferences) as JsonObject;
                    if (root == null) continue;

                    if (root["ConversationProfile"] is JsonObject cpLog)
                    {
                        cpLog["Name"] = profile.Name;
                        cpLog["PreviewContent"] = GetPreviewData(profile);
                        
                        activity.UpdateCachedPreferences(root.ToJsonString());
                        await _activityRepository.UpdateAsync(activity);
                    }
                }
                catch
                {
                    // Ignore parsing errors for individual activities
                }
            }
        }

        private async System.Threading.Tasks.Task SynchronizeChatsAsync(ConversationProfile profile)
        {
            var chats = await _chatRepository.GetByConversationProfileIdAsync(profile.Id);
            foreach (var chat in chats)
            {
                try
                {
                    var root = string.IsNullOrEmpty(chat.CachedPreferences) 
                        ? new JsonObject() 
                        : JsonNode.Parse(chat.CachedPreferences) as JsonObject ?? new JsonObject();

                    if (root["ConversationProfile"] is not JsonObject cpPref)
                    {
                        cpPref = new JsonObject();
                        root["ConversationProfile"] = cpPref;
                    }

                    cpPref["Name"] = profile.Name;
                    cpPref["PreviewContent"] = GetPreviewData(profile);
                    
                    chat.UpdateCachedPreferences(root.ToJsonString());
                    await _chatRepository.UpdateAsync(chat);
                }
                catch
                {
                    // Ignore parsing errors
                }
            }
        }

        public ConversationProfile Create(string userId, string name, bool enabled, string? description, string payloadJson)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));
            if (string.IsNullOrWhiteSpace(name))
                throw ApplicationValidationException.RequiredField(nameof(name));

            CheckNameUniqueness(name);

            var profile = new ConversationProfile(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                profile: _currentUserService.Profile ?? string.Empty,
                userId: userId,
                name: name,
                enabled: enabled,
                payloadJson: payloadJson ?? "{}",
                description: description);

            _profiles.Add(profile);

            var snapshot = SerializeSnapshot(profile);
            var actionMessage = MapActionToMessage(ConversationProfileChangeType.Created);
            var enhanced = AddAction(snapshot, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        public ConversationProfile CreateFromJson(string jsonContent, string userId)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                throw ApplicationValidationException.RequiredField(nameof(jsonContent));
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            // Validate structure loosely (must be object)
            JsonObject root = ParseToObject(jsonContent);

            // Extract name and enabled from JSON (they can be at root level or in general object for backward compatibility)
            string? name = null;
            bool enabled;
            
            // Try to get name from root first, then from general object
            if (root.TryGetPropertyValue("name", out var nameNode))
            {
                name = nameNode?.ToString();
            }
            else if (root["general"] is JsonObject general && general.TryGetPropertyValue("name", out var generalNameNode))
            {
                name = generalNameNode?.ToString();
            }
            
            if (name == null)
            {
                // Generate a default name
                name = $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";
            }
            
            // Try to get enabled from root first, then from general object
            if (root["enabled"] != null && 
                (root["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.True || 
                 root["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.False))
            {
                enabled = root["enabled"]!.GetValue<bool>();
            }
            else if (root["general"] is JsonObject general2 && general2["enabled"] != null &&
                     (general2["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.True || 
                      general2["enabled"]!.GetValueKind() == System.Text.Json.JsonValueKind.False))
            {
                enabled = general2["enabled"]!.GetValue<bool>();
            }
            else
            {
                enabled = true; // Default to enabled
            }
            
            // Check uniqueness for the name
            CheckNameUniqueness(name);

            // Extract description from JSON if present
            string? description = null;
            if (root.TryGetPropertyValue("description", out var descriptionNode) && 
                descriptionNode != null && 
                descriptionNode.GetValueKind() == System.Text.Json.JsonValueKind.String)
            {
                description = descriptionNode.GetValue<string>();
            }
            else if (root["general"] is JsonObject general && 
                     general.TryGetPropertyValue("description", out var descriptionNodeGeneral) && 
                     descriptionNodeGeneral != null && 
                     descriptionNodeGeneral.GetValueKind() == System.Text.Json.JsonValueKind.String)
            {
                description = descriptionNodeGeneral.GetValue<string>();
                // We should also remove it from general so it doesn't stay there
                general.Remove("description");
            }

            // Remove id, userId, updatedAt, name, enabled, description from payload JSON if present
            // These fields should only come from ConversationProfile entity metadata
            root.Remove("id");
            root.Remove("userId");
            root.Remove("updatedAt");
            root.Remove("name");
            root.Remove("enabled");
            root.Remove("description");

            var cleanedJsonContent = root.ToJsonString(_jsonOptions);

            var profile = new ConversationProfile(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                profile: _currentUserService.Profile ?? string.Empty,
                userId: userId,
                name: name,
                enabled: enabled,
                payloadJson: cleanedJsonContent,
                description: description);

            _profiles.Add(profile);

            var snapshot = SerializeSnapshot(profile);
            var actionMessage = MapActionToMessage(ConversationProfileChangeType.Created);
            var enhanced = AddAction(snapshot, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        private JsonObject ParseToObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new JsonObject();
            }

            try 
            {
                // Try to parse with JsonNode.Parse first
                var node = JsonNode.Parse(json);
                if (node is JsonObject obj) return obj;
            }
            catch (System.Text.Json.JsonException)
            {
                // If parsing fails due to duplicate keys or other JSON issues,
                // try to deserialize as dictionary which might handle duplicates
                try
                {
                    var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(json);
                    if (dict != null)
                    {
                        var jsonObject = new JsonObject();
                        foreach (var kv in dict)
                        {
                            // Convert the value to JsonNode
                            var valueJson = System.Text.Json.JsonSerializer.Serialize(kv.Value);
                            var valueNode = JsonNode.Parse(valueJson);
                            jsonObject[kv.Key] = valueNode;
                        }
                        return jsonObject;
                    }
                }
                catch
                {
                    // Fallback
                }
            }
            catch
            {
                // Fallback
            }
            return new JsonObject();
        }

        private static string SerializeSnapshot(ConversationProfile profile, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = profile.Id,
                ["userId"] = profile.UserId,
                ["name"] = profile.Name,
                ["enabled"] = profile.Enabled,
                ["description"] = profile.Description,
                ["updatedAt"] = profile.UpdatedAt,
                ["payloadJson"] = profile.PayloadJson
            };
            if (deleted) payload["deleted"] = true;
            return JsonSerializer.Serialize(payload);
        }

        private static string AddAction(string snapshotJson, string actionMessage)
        {
            try
            {
                var snapshot = JsonSerializer.Deserialize<Dictionary<string, object?>>(snapshotJson);
                if (snapshot != null)
                {
                    snapshot["action"] = actionMessage;
                    return JsonSerializer.Serialize(snapshot);
                }
            }
            catch
            {
                // ignore and fall back
            }

            return snapshotJson;
        }

        private string MapActionToMessage(ConversationProfileChangeType changeType, ConversationProfile? previousProfile = null, ConversationProfile? currentProfile = null)
        {
            return changeType switch
            {
                ConversationProfileChangeType.Created => _localizer["ConversationProfileCreated"],
                ConversationProfileChangeType.BaseUpdated => GenerateBaseUpdatedMessage(previousProfile, currentProfile),
                ConversationProfileChangeType.PayloadUpdated => _localizer["ConversationProfilePayloadUpdated"],
                ConversationProfileChangeType.Deleted => _localizer["ConversationProfileDeleted"],
                ConversationProfileChangeType.Duplicated => _localizer["ConversationProfileDuplicated"],
                _ => _localizer["ConversationProfileUpdated"]
            };
        }

        private string GenerateBaseUpdatedMessage(ConversationProfile? previousProfile, ConversationProfile? currentProfile)
        {
            if (previousProfile == null || currentProfile == null)
                return _localizer["ConversationProfileBaseUpdated"];

            var changes = new List<string>();

            if (previousProfile.Name != currentProfile.Name)
                changes.Add(_localizer["ConversationProfileNameUpdated", previousProfile.Name, currentProfile.Name]);

            if (previousProfile.Enabled != currentProfile.Enabled)
                changes.Add(_localizer["ConversationProfileEnabledUpdated", currentProfile.Enabled ? "enabled" : "disabled"]);

            if (previousProfile.Description != currentProfile.Description)
                changes.Add(_localizer["ConversationProfileDescriptionUpdated"]);

            if (changes.Count == 0)
                return _localizer["ConversationProfileBaseUpdated"];

            if (changes.Count == 1)
                return changes[0];

            return _localizer["ConversationProfileMultipleBaseUpdates"];
        }

        public void Delete(string id)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            _profiles.Remove(profile);

            var json = SerializeSnapshot(profile, deleted: true);
            var actionMessage = MapActionToMessage(ConversationProfileChangeType.Deleted);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);
        }

        private void CheckNameUniqueness(string name, string? excludeId = null)
        {
            var allProfiles = _profiles.GetAll();
            foreach (var profile in allProfiles)
            {
                // Skip the profile being updated
                if (excludeId != null && profile.Id == excludeId)
                    continue;

                if (profile.Name == name)
                {
                    throw new ApplicationValidationException($"A conversation profile with the name '{name}' already exists.");
                }
            }
        }

        public string GetPreviewData(ConversationProfile profile)
        {
            // Parse the payload JSON
            JsonObject root;
            try
            {
                root = JsonNode.Parse(profile.PayloadJson) as JsonObject ?? new JsonObject();
            }
            catch
            {
                root = new JsonObject();
            }

            // Create a copy for preview
            var preview = new JsonObject();

            // Note: Metadata fields (id, name, description, enabled, userId, updatedAt) are NOT included in preview

            // Copy all fields from payload, excluding those ending with "_options" or "_help"
            foreach (var kv in root)
            {
                if (kv.Key.EndsWith("_options", StringComparison.OrdinalIgnoreCase) || 
                    kv.Key.EndsWith("_help", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Recursively filter nested objects
                var filteredValue = FilterMetaFields(kv.Value);
                if (filteredValue != null)
                {
                    preview[kv.Key] = filteredValue.DeepClone();
                }
            }

            return ConvertToMarkdown(preview, "Conversation Profile");
        }

        private string ConvertToMarkdown(JsonNode? node, string title, int level = 3)
        {
            var sb = new System.Text.StringBuilder();
            
            if (node is JsonObject obj)
            {
                if (!string.IsNullOrWhiteSpace(title))
                {
                    sb.AppendLine($"{new string('#', level)} {title}");
                }

                foreach (var kv in obj)
                {
                    if (kv.Value is JsonObject || kv.Value is JsonArray)
                    {
                        sb.Append(ConvertToMarkdown(kv.Value, kv.Key, level + 1));
                    }
                    else
                    {
                        var key = char.ToUpper(kv.Key[0]) + kv.Key.Substring(1);
                        sb.AppendLine($"- {key}: {kv.Value}");
                    }
                }
                sb.AppendLine();
            }
            else if (node is JsonArray array)
            {
                if (!string.IsNullOrWhiteSpace(title))
                {
                    sb.AppendLine($"{new string('#', level)} {title}");
                }

                foreach (var item in array)
                {
                    if (item is JsonObject || item is JsonArray)
                    {
                        sb.Append(ConvertToMarkdown(item, "", level + 1));
                    }
                    else
                    {
                        sb.AppendLine($"- {item}");
                    }
                }
                sb.AppendLine();
            }

            return sb.ToString();
        }

        private JsonNode? FilterMetaFields(JsonNode? node)
        {
            if (node is JsonObject obj)
            {
                var filtered = new JsonObject();
                foreach (var kv in obj)
                {
                    if (kv.Key.EndsWith("_options", StringComparison.OrdinalIgnoreCase) || 
                        kv.Key.EndsWith("_help", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var filteredValue = FilterMetaFields(kv.Value);
                    if (filteredValue != null)
                    {
                        filtered[kv.Key] = filteredValue.DeepClone();
                    }
                }
                return filtered;
            }
            else if (node is JsonArray array)
            {
                var filteredArray = new JsonArray();
                foreach (var item in array)
                {
                    var filteredItem = FilterMetaFields(item);
                    if (filteredItem != null)
                    {
                        filteredArray.Add(filteredItem.DeepClone());
                    }
                }
                return filteredArray;
            }
            else
            {
                return node?.DeepClone();
            }
        }
    }
}
