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

        public ConversationProfile CreateBase(string title, string userId)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw ApplicationValidationException.RequiredField(nameof(title));
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            // Construct minimal JSON payload
            var payload = new JsonObject
            {
                ["basic"] = new JsonObject
                {
                    ["name"] = title,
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

        public ConversationProfile UpdateBase(string id, string? title, bool? isEnabled, string? userId)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            // Update JSON if title/enabled/profileVersion provided
            if (title != null || isEnabled != null)
            {
                var root = ParseToObject(profile.PayloadJson);
                
                // Ensure basic object exists
                if (root["basic"] is not JsonObject basic)
                {
                    basic = new JsonObject();
                    root["basic"] = basic;
                }

                if (title != null) basic["name"] = title;
                if (isEnabled != null) basic["enabled"] = isEnabled;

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

            profile.UpdatePayload(payloadJson);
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
            JsonNode? root = ParseToObject(jsonContent);

            var profile = new ConversationProfile(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                userId: userId,
                payloadJson: jsonContent);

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
                var node = JsonNode.Parse(json);
                if (node is JsonObject obj) return obj;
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
    }
}
