using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Artasoft.Utils.Application;
using Domain;

namespace Application
{
    public class ConversationProfileService
    {
        private const string EntityName = "ConversationProfile";

        private readonly IConversationProfileRepository _profiles;
        private readonly IChronicleClient _chronicleClient;

        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public ConversationProfileService(
            IConversationProfileRepository profiles,
            IChronicleClient chronicleClient)
        {
            _profiles = profiles;
            _chronicleClient = chronicleClient;
        }

        public IEnumerable<ConversationProfile> ListRaw() => _profiles.GetAll();

        public ConversationProfile GetById(string id, bool throwIfNotFound = false)
        {
            var profile = _profiles.GetById(id);
            if (profile == null && throwIfNotFound)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);
            return profile!;
        }

        public ConversationProfile CreateBase(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            // Generate a default name
            var defaultName = $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";

            // Construct minimal JSON payload
            var payload = new JsonObject
            {
                ["basic"] = new JsonObject
                {
                    ["name"] = defaultName,
                    ["enabled"] = true
                }
            };

            var profile = ConversationProfile.CreateBase(userId, payload.ToJsonString(_jsonOptions));
            _profiles.Add(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, "Conversation profile created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        public ConversationProfile UpdateBase(string id, bool? isEnabled, string? userId)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            // Update JSON if enabled provided
            if (isEnabled != null)
            {
                var root = ParseToObject(profile.PayloadJson);
                
                // Ensure basic object exists
                if (root["basic"] is not JsonObject basic)
                {
                    basic = new JsonObject();
                    root["basic"] = basic;
                }

                basic["enabled"] = isEnabled;

                // Ensure name exists in basic object
                if (!basic.ContainsKey("name") || string.IsNullOrWhiteSpace(basic["name"]?.ToString()))
                {
                    basic["name"] = $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";
                }

                // Remove id, userId, updatedAt from payload JSON if present
                // These fields should only come from ConversationProfile entity metadata
                root.Remove("id");
                root.Remove("userId");
                root.Remove("updatedAt");

                profile.UpdatePayload(root.ToJsonString(_jsonOptions));
            }

            profile.UpdateBase(userId);
            _profiles.Update(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, "Conversation profile base updated");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        public ConversationProfile UpdatePayload(string id, string payloadJson, string actionMessage)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            // Parse and clean the payload JSON
            JsonObject root = ParseToObject(payloadJson);
            
            // Validate that basic object exists
            if (root["basic"] is JsonObject basic)
            {
                // Validate that basic.name exists and is not empty
                var name = basic["name"]?.ToString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw ApplicationValidationException.RequiredField("basic >> name");
                }
                
                // Validate that basic.enabled exists (must be a boolean)
                if (!basic.ContainsKey("enabled"))
                {
                    throw ApplicationValidationException.RequiredField("basic.enabled");
                }
                
                // Check if enabled is a valid boolean
                var enabledValue = basic["enabled"];
                if (enabledValue == null || 
                    (enabledValue.GetValueKind() != System.Text.Json.JsonValueKind.True && 
                     enabledValue.GetValueKind() != System.Text.Json.JsonValueKind.False))
                {
                    throw new ApplicationValidationException("basic.enabled must be a boolean value (true or false)");
                }
                
                // Check if the new name is different from current name
                var currentRoot = ParseToObject(profile.PayloadJson);
                var currentBasic = currentRoot["basic"] as JsonObject;
                var currentName = currentBasic?["name"]?.ToString();
                
                if (name != currentName)
                {
                    // Check uniqueness for the new name
                    CheckNameUniqueness(name, excludeId: profile.Id);
                }
            }
            else
            {
                // If basic object doesn't exist, we should create it with a default name
                // But according to requirements, basic object is required
                throw ApplicationValidationException.RequiredField("basic");
            }

            // Remove id, userId, updatedAt from payload JSON if present
            // These fields should only come from ConversationProfile entity metadata
            root.Remove("id");
            root.Remove("userId");
            root.Remove("updatedAt");

            var cleanedPayloadJson = root.ToJsonString(_jsonOptions);
            
            profile.UpdatePayload(cleanedPayloadJson);
            _profiles.Update(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, actionMessage);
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

            // Validate that basic object exists
            if (root["basic"] is JsonObject basic)
            {
                // Validate that basic.name exists and is not empty
                var name = basic["name"]?.ToString();
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw ApplicationValidationException.RequiredField("basic.name");
                }
                
                // Validate that basic.enabled exists (must be a boolean)
                if (!basic.ContainsKey("enabled"))
                {
                    throw ApplicationValidationException.RequiredField("basic.enabled");
                }
                
                // Check if enabled is a valid boolean
                var enabledValue = basic["enabled"];
                if (enabledValue == null || 
                    (enabledValue.GetValueKind() != System.Text.Json.JsonValueKind.True && 
                     enabledValue.GetValueKind() != System.Text.Json.JsonValueKind.False))
                {
                    throw new ApplicationValidationException("basic.enabled must be a boolean value (true or false)");
                }
                
                // Check uniqueness for the name
                CheckNameUniqueness(name);
            }
            else
            {
                // If basic object doesn't exist, we should create it with a default name
                // But according to requirements, basic object is required
                throw ApplicationValidationException.RequiredField("basic");
            }

            // Remove id, userId, updatedAt from payload JSON if present
            // These fields should only come from ConversationProfile entity metadata
            root.Remove("id");
            root.Remove("userId");
            root.Remove("updatedAt");

            var cleanedJsonContent = root.ToJsonString(_jsonOptions);

            var profile = new ConversationProfile(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                userId: userId,
                payloadJson: cleanedJsonContent);

            _profiles.Add(profile);

            var snapshot = SerializeSnapshot(profile);
            var enhanced = AddAction(snapshot, "Conversation profile created from JSON");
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

        public void Delete(string id)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            _profiles.Remove(profile);

            var json = SerializeSnapshot(profile, deleted: true);
            var enhanced = AddAction(json, "Conversation profile deleted");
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

                var root = ParseToObject(profile.PayloadJson);
                if (root["basic"] is JsonObject basic)
                {
                    var existingName = basic["name"]?.ToString();
                    if (existingName == name)
                    {
                        throw new ApplicationValidationException($"A conversation profile with the name '{name}' already exists.");
                    }
                }
            }
        }
    }
}
