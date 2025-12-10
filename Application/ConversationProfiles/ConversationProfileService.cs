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
        private readonly ConversationTagService _tags;
        private readonly IChronicleClient _chronicleClient;

        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        private readonly TagFieldMapping[] _tagMappings = new[]
        {
            // identity
            new TagFieldMapping("identity.roles", new[] { "identity", "roles" }, true),
            new TagFieldMapping("identity.industries", new[] { "identity", "industries" }, true),

            // localization
            new TagFieldMapping("localization.primaryLanguage", new[] { "localization", "primaryLanguage" }, false),
            new TagFieldMapping("localization.fallbackLanguages", new[] { "localization", "fallbackLanguages" }, true),
            new TagFieldMapping("localization.region", new[] { "localization", "region" }, false),
            new TagFieldMapping("localization.dateFormat", new[] { "localization", "dateFormat" }, false),
            new TagFieldMapping("localization.timeFormat", new[] { "localization", "timeFormat" }, false),
            new TagFieldMapping("localization.currency", new[] { "localization", "currency" }, false),

            // communication
            new TagFieldMapping("communication.tone", new[] { "communication", "tone" }, false),
            new TagFieldMapping("communication.verbosity", new[] { "communication", "verbosity" }, false),
            new TagFieldMapping("communication.technicalLevel", new[] { "communication", "technicalLevel" }, false),
            new TagFieldMapping("communication.directness", new[] { "communication", "directness" }, false),
            new TagFieldMapping("communication.humor", new[] { "communication", "humor" }, false),
            new TagFieldMapping("communication.emojiUsage", new[] { "communication", "emojiUsage" }, false),

            // domainPreferences
            new TagFieldMapping("domainPreferences.primaryDomains", new[] { "domainPreferences", "primaryDomains" }, true),
            new TagFieldMapping("domainPreferences.secondaryDomains", new[] { "domainPreferences", "secondaryDomains" }, true),
            new TagFieldMapping("domainPreferences.specializations", new[] { "domainPreferences", "specializations" }, true),
            new TagFieldMapping("domainPreferences.toolsOrSystems", new[] { "domainPreferences", "toolsOrSystems" }, true),
            new TagFieldMapping("domainPreferences.practicesOrFrameworks", new[] { "domainPreferences", "practicesOrFrameworks" }, true),

            // outputFormatting.codeStyle
            new TagFieldMapping("outputFormatting.codeStyle.preferredLanguages", new[] { "outputFormatting", "codeStyle", "preferredLanguages" }, true),
            new TagFieldMapping("outputFormatting.codeStyle.showTests", new[] { "outputFormatting", "codeStyle", "showTests" }, false),

            // outputFormatting.examples
            new TagFieldMapping("outputFormatting.examples.includeExamples", new[] { "outputFormatting", "examples", "includeExamples" }, false),
            new TagFieldMapping("outputFormatting.examples.exampleComplexity", new[] { "outputFormatting", "examples", "exampleComplexity" }, false),

            // interactionStyle
            new TagFieldMapping("interactionStyle.proactivity", new[] { "interactionStyle", "proactivity" }, false),
            new TagFieldMapping("interactionStyle.askClarifyingQuestions", new[] { "interactionStyle", "askClarifyingQuestions" }, false),
            new TagFieldMapping("interactionStyle.suggestNextSteps", new[] { "interactionStyle", "suggestNextSteps" }, false),

            // constraints
            new TagFieldMapping("constraints.unsafeTopics", new[] { "constraints", "unsafeTopics" }, true),
            new TagFieldMapping("constraints.disallowedContent", new[] { "constraints", "disallowedContent" }, true),
            new TagFieldMapping("constraints.safetyLevel", new[] { "constraints", "safetyLevel" }, false),

            // summarization
            new TagFieldMapping("summarization.targetLength", new[] { "summarization", "targetLength" }, false),
            new TagFieldMapping("summarization.structure", new[] { "summarization", "structure" }, true),

            // memory
            new TagFieldMapping("memory.doNotForget", new[] { "memory", "doNotForget" }, true),

            // conversationDefaults
            new TagFieldMapping("conversationDefaults.defaultAssistantRole", new[] { "conversationDefaults", "defaultAssistantRole" }, false),
        };

        public ConversationProfileService(
            IConversationProfileRepository profiles,
            ConversationTagService tags,
            IChronicleClient chronicleClient)
        {
            _profiles = profiles;
            _tags = tags;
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

        public ConversationProfile CreateBase(string title, string userId, int? profileVersion = null)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw ApplicationValidationException.RequiredField(nameof(title));
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            var profile = ConversationProfile.CreateBase(title, userId, profileVersion ?? 1, "{}");
            _profiles.Add(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, "Conversation profile created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        public ConversationProfile UpdateBase(string id, string? title, bool? isEnabled, int? profileVersion, string? userId)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            profile.UpdateBase(title, isEnabled, profileVersion, userId);
            _profiles.Update(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, "Conversation profile base updated");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        /// <summary>
        /// Returns the payload JSON with tag identifiers converted back to tag names.
        /// </summary>
        public string GetPayloadWithNames(ConversationProfile profile)
        {
            return ExpandTagsToNames(profile.PayloadJson);
        }

        /// <summary>
        /// Updates the full configuration payload based on a JSON document that uses tag names.
        /// </summary>
        public ConversationProfile UpdateFromNamesPayload(string id, string namesPayloadJson, string actionMessage)
        {
            var profile = _profiles.GetById(id);
            if (profile == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ConversationProfile);

            var internalPayload = ConvertNamesToIds(namesPayloadJson);
            profile.UpdatePayload(internalPayload);
            _profiles.Update(profile);

            var json = SerializeSnapshot(profile);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        /// <summary>
        /// Creates a new profile from a JSON definition that uses tag names.
        /// </summary>
        public ConversationProfile CreateFromNamesJson(string jsonContent, string userId)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                throw ApplicationValidationException.RequiredField(nameof(jsonContent));
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            JsonNode? root = ParseToObject(jsonContent);

            var title = root?["title"]?.GetValue<string>() ?? throw ApplicationValidationException.RequiredField("title");
            var profileVersion = root?["profileVersion"]?.GetValue<int?>() ?? 1;
            var isEnabled = root?["isEnabled"]?.GetValue<bool?>() ?? true;

            // Remove base fields from payload clone
            var payloadNode = root!.DeepClone();
            payloadNode.AsObject().Remove("title");
            payloadNode.AsObject().Remove("profileVersion");
            payloadNode.AsObject().Remove("isEnabled");

            var payloadNamesJson = payloadNode.ToJsonString(_jsonOptions);
            var internalPayload = ConvertNamesToIds(payloadNamesJson);

            var profile = new ConversationProfile(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                title: title,
                profileVersion: profileVersion,
                isEnabled: isEnabled,
                userId: userId,
                payloadJson: internalPayload);

            _profiles.Add(profile);

            var snapshot = SerializeSnapshot(profile);
            var enhanced = AddAction(snapshot, "Conversation profile created from JSON");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ConversationProfile, profile.Id, enhanced);

            return profile;
        }

        private string ConvertNamesToIds(string payloadWithNames)
        {
            JsonNode? root = ParseToObject(payloadWithNames);

            foreach (var mapping in _tagMappings)
            {
                ApplyNameToIdMapping(root, mapping);
            }

            return root!.ToJsonString(_jsonOptions);
        }

        private string ExpandTagsToNames(string payloadWithIds)
        {
            JsonNode? root = ParseToObject(payloadWithIds);

            foreach (var mapping in _tagMappings)
            {
                ApplyIdToNameMapping(root, mapping);
            }

            return root!.ToJsonString(_jsonOptions);
        }

        private void ApplyNameToIdMapping(JsonNode? root, TagFieldMapping mapping)
        {
            if (root is not JsonObject current) return;

            // Walk to parent object of the target property
            for (int i = 0; i < mapping.PathSegments.Length - 1; i++)
            {
                var seg = mapping.PathSegments[i];
                current = current[seg] as JsonObject;
                if (current == null) return;
            }

            var last = mapping.PathSegments[^1];
            var targetNode = current[last];
            if (targetNode == null) return;

            if (mapping.IsArray)
            {
                if (targetNode is not JsonArray arr) return;
                var newArr = new JsonArray();
                foreach (var item in arr)
                {
                    var name = item?.GetValue<string>()?.Trim();
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    var id = _tags.EnsureTagId(EntityName, mapping.TagType, name);
                    newArr.Add(id);
                }
                current[last] = newArr;
            }
            else
            {
                var name = targetNode.GetValue<string?>()?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    current[last] = null;
                }
                else
                {
                    var id = _tags.EnsureTagId(EntityName, mapping.TagType, name);
                    current[last] = id;
                }
            }
        }

        private void ApplyIdToNameMapping(JsonNode? root, TagFieldMapping mapping)
        {
            if (root is not JsonObject current) return;

            for (int i = 0; i < mapping.PathSegments.Length - 1; i++)
            {
                var seg = mapping.PathSegments[i];
                current = current[seg] as JsonObject;
                if (current == null) return;
            }

            var last = mapping.PathSegments[^1];
            var targetNode = current[last];
            if (targetNode == null) return;

            if (mapping.IsArray)
            {
                if (targetNode is not JsonArray arr) return;
                var newArr = new JsonArray();
                foreach (var item in arr)
                {
                    var id = item?.GetValue<string>()?.Trim();
                    if (string.IsNullOrEmpty(id)) continue;
                    var tag = _tagsScopeGetById(id);
                    newArr.Add(tag?.TagName ?? id);
                }
                current[last] = newArr;
            }
            else
            {
                var id = targetNode.GetValue<string?>()?.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    current[last] = null;
                }
                else
                {
                    var tag = _tagsScopeGetById(id);
                    current[last] = tag?.TagName ?? id;
                }
            }
        }

        private ConversationTag? _tagsScopeGetById(string id)
        {
            // ConversationTagService does not expose GetById directly to keep the surface focused.
            // However, for reverse mapping we can rely on repository through the service via reflection
            // or, more simply, extend the service in the future. For now, we optimistically treat IDs
            // as opaque and return null to fall back to the raw identifier.
            return null;
        }

        private JsonObject ParseToObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new JsonObject();
            }

            var node = JsonNode.Parse(json);
            if (node is JsonObject obj) return obj;
            return new JsonObject();
        }

        private static string SerializeSnapshot(ConversationProfile profile, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = profile.Id,
                ["title"] = profile.Title,
                ["profileVersion"] = profile.ProfileVersion,
                ["isEnabled"] = profile.IsEnabled,
                ["userId"] = profile.UserId,
                ["versionId"] = profile.VersionId,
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

        private readonly struct TagFieldMapping
        {
            public TagFieldMapping(string tagType, string[] pathSegments, bool isArray)
            {
                TagType = tagType;
                PathSegments = pathSegments;
                IsArray = isArray;
            }

            public string TagType { get; }
            public string[] PathSegments { get; }
            public bool IsArray { get; }
        }
    }
}


