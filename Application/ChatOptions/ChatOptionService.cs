using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Artasoft.ActionFramework.Application;
using Artasoft.Utils.Application;
using Domain;
using Microsoft.Extensions.Localization;

namespace Application
{
    public class ChatOptionService
    {
        private readonly IChatOptionRepository _chatOptions;
        private readonly IActionActivityRepository _activityRepository;
        private readonly Chat.IChatRepository _chatRepository;
        private readonly IChronicleClient _chronicleClient;
        private readonly ICurrentUserService _currentUserService;

        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        public ChatOptionService(
            IChatOptionRepository chatOptions,
            IActionActivityRepository activityRepository,
            Chat.IChatRepository chatRepository,
            IChronicleClient chronicleClient,
            ICurrentUserService currentUserService)
        {
            _chatOptions = chatOptions;
            _activityRepository = activityRepository;
            _chatRepository = chatRepository;
            _chronicleClient = chronicleClient;
            _currentUserService = currentUserService;
        }

        public IEnumerable<ChatOption> ListRaw() => _chatOptions.GetAll();

        public ChatOption GetById(string id, bool throwIfNotFound = false)
        {
            var chatOption = _chatOptions.GetById(id);
            if (chatOption == null && throwIfNotFound)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatOption);
            return chatOption!;
        }

        public ChatOption CreateBase(string userId, string name, bool enabled = true, bool @protected = false, string? description = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            CheckNameUniqueness(name);

            var chatOption = ChatOption.CreateBase(_currentUserService.Profile ?? string.Empty, userId, name, enabled, @protected, description: description);
            _chatOptions.Add(chatOption);

            var json = SerializeSnapshot(chatOption);
            var actionMessage = "Chat option created";
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatOption, chatOption.Id, enhanced);

            return chatOption;
        }

        public ChatOption Create(string userId, string name, bool enabled, bool @protected, string? description, string payloadJson)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));
            if (string.IsNullOrWhiteSpace(name))
                throw ApplicationValidationException.RequiredField(nameof(name));

            CheckNameUniqueness(name);

            var chatOption = new ChatOption(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                profile: _currentUserService.Profile ?? string.Empty,
                userId: userId,
                name: name,
                enabled: enabled,
                @protected: @protected,
                payloadJson: payloadJson ?? "{}",
                description: description);

            _chatOptions.Add(chatOption);

            var snapshot = SerializeSnapshot(chatOption);
            var actionMessage = "Chat option created";
            var enhanced = AddAction(snapshot, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatOption, chatOption.Id, enhanced);

            return chatOption;
        }

        public ChatOption CreateFromJson(string jsonContent, string userId)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                throw ApplicationValidationException.RequiredField(nameof(jsonContent));
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(userId));

            JsonObject root = ParseToObject(jsonContent);

            string? name = null;
            if (root.TryGetPropertyValue("name", out var nameNode)) name = nameNode?.ToString();
            if (name == null) name = $"ChatOption {DateTime.UtcNow:yyyyMMdd-HHmmss}";

            bool enabled = true;
            if (root.TryGetPropertyValue("enabled", out var enabledNode) && (enabledNode!.GetValueKind() == JsonValueKind.True || enabledNode!.GetValueKind() == JsonValueKind.False))
                enabled = enabledNode.GetValue<bool>();

            bool @protected = false;
            if (root.TryGetPropertyValue("protected", out var protectedNode) && (protectedNode!.GetValueKind() == JsonValueKind.True || protectedNode!.GetValueKind() == JsonValueKind.False))
                @protected = protectedNode.GetValue<bool>();

            CheckNameUniqueness(name);

            string? description = null;
            if (root.TryGetPropertyValue("description", out var descriptionNode) && descriptionNode != null && descriptionNode.GetValueKind() == JsonValueKind.String)
                description = descriptionNode.GetValue<string>();

            root.Remove("id");
            root.Remove("userId");
            root.Remove("updatedAt");
            root.Remove("name");
            root.Remove("enabled");
            root.Remove("description");
            root.Remove("protected");

            var cleanedJsonContent = root.ToJsonString(_jsonOptions);

            var chatOption = new ChatOption(
                id: Artasoft.Utils.Domain.NanoId.NewNanoId(),
                profile: _currentUserService.Profile ?? string.Empty,
                userId: userId,
                name: name,
                enabled: enabled,
                @protected: @protected,
                payloadJson: cleanedJsonContent,
                description: description);

            _chatOptions.Add(chatOption);

            var snapshot = SerializeSnapshot(chatOption);
            var actionMessage = "Chat option created from JSON";
            var enhanced = AddAction(snapshot, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatOption, chatOption.Id, enhanced);

            return chatOption;
        }

        public async Task<ChatOption> UpdateBase(string id, bool? isEnabled, string? userId, string? name = null, bool? @protected = null, string? description = null)
        {
            var chatOption = _chatOptions.GetById(id);
            if (chatOption == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatOption);

            if (chatOption.Protected)
            {
                if (isEnabled != null && isEnabled != chatOption.Enabled)
                    throw new ApplicationValidationException("Cannot change 'Enabled' status of a protected chat option.");
                if (name != null && name != chatOption.Name)
                    throw new ApplicationValidationException("Cannot change 'Name' of a protected chat option.");
            }

            if (name != null && name != chatOption.Name)
            {
                CheckNameUniqueness(name, excludeId: chatOption.Id);
            }

            var previousChatOption = new ChatOption(
                chatOption.Id,
                chatOption.Profile,
                chatOption.UserId,
                chatOption.Name,
                chatOption.Enabled,
                chatOption.Protected,
                chatOption.PayloadJson,
                chatOption.Description,
                chatOption.UpdatedAt
            );

            chatOption.UpdateBase(userId, name, isEnabled, @protected, description);
            _chatOptions.Update(chatOption);

            var json = SerializeSnapshot(chatOption);
            var actionMessage = GenerateBaseUpdatedMessage(previousChatOption, chatOption);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatOption, chatOption.Id, enhanced);

            await SynchronizeActivitiesAsync(chatOption);
            await SynchronizeChatsAsync(chatOption);

            return chatOption;
        }

        public async Task<ChatOption> UpdatePayload(string id, string payloadJson, string actionMessage)
        {
            var chatOption = _chatOptions.GetById(id);
            if (chatOption == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatOption);

            JsonObject root = ParseToObject(payloadJson);

            // Special rules for protected items
            if (chatOption.Protected)
            {
                if (root.TryGetPropertyValue("name", out var nameNode) && nameNode?.ToString() != chatOption.Name)
                {
                    throw new ApplicationValidationException("Cannot change 'Name' of a protected chat option.");
                }
                if (root.TryGetPropertyValue("enabled", out var enabledNode) && enabledNode?.GetValue<bool>() != chatOption.Enabled)
                {
                    throw new ApplicationValidationException("Cannot change 'Enabled' status of a protected chat option.");
                }
            }

            // Extract metadata if present and update base
            string? nameToUpdate = null;
            if (root.TryGetPropertyValue("name", out var n)) nameToUpdate = n?.ToString();
            
            bool? enabledToUpdate = null;
            if (root.TryGetPropertyValue("enabled", out var e) && e != null && (e.GetValueKind() == JsonValueKind.True || e.GetValueKind() == JsonValueKind.False))
                enabledToUpdate = e.GetValue<bool>();

            string? descriptionToUpdate = null;
            bool descriptionFound = false;
            if (root.TryGetPropertyValue("description", out var d) && d != null && d.GetValueKind() == JsonValueKind.String)
            {
                descriptionToUpdate = d.GetValue<string>();
                descriptionFound = true;
            }

            if (nameToUpdate != null && nameToUpdate != chatOption.Name)
                CheckNameUniqueness(nameToUpdate, excludeId: chatOption.Id);

            root.Remove("id");
            root.Remove("userId");
            root.Remove("updatedAt");
            root.Remove("name");
            root.Remove("enabled");
            root.Remove("description");
            root.Remove("protected");

            var cleanedPayloadJson = root.ToJsonString(_jsonOptions);

            if (nameToUpdate != null || enabledToUpdate != null || descriptionFound)
            {
                chatOption.UpdateBase(null, nameToUpdate, enabledToUpdate, null, descriptionToUpdate);
            }

            chatOption.UpdatePayload(cleanedPayloadJson);
            _chatOptions.Update(chatOption);

            var json = SerializeSnapshot(chatOption);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatOption, chatOption.Id, enhanced);

            await SynchronizeActivitiesAsync(chatOption);
            await SynchronizeChatsAsync(chatOption);

            return chatOption;
        }

        private async System.Threading.Tasks.Task SynchronizeActivitiesAsync(ChatOption chatOption)
        {
            var activities = await _activityRepository.GetByChatOptionIdAsync(chatOption.Id);
            foreach (var activity in activities)
            {
                if (string.IsNullOrEmpty(activity.CachedPreferences)) continue;

                try
                {
                    var root = JsonNode.Parse(activity.CachedPreferences) as JsonObject;
                    if (root == null) continue;

                    if (root["ChatOption"] is JsonObject coLog)
                    {
                        coLog["Name"] = chatOption.Name;
                        coLog["PreviewContent"] = GetPreviewData(chatOption);
                        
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

        private async System.Threading.Tasks.Task SynchronizeChatsAsync(ChatOption chatOption)
        {
            var chats = await _chatRepository.GetByChatOptionIdAsync(chatOption.Id);
            foreach (var chat in chats)
            {
                try
                {
                    var root = string.IsNullOrEmpty(chat.CachedPreferences) 
                        ? new JsonObject() 
                        : JsonNode.Parse(chat.CachedPreferences) as JsonObject ?? new JsonObject();

                    if (root["ChatOption"] is not JsonObject coPref)
                    {
                        coPref = new JsonObject();
                        root["ChatOption"] = coPref;
                    }

                    coPref["Name"] = chatOption.Name;
                    coPref["PreviewContent"] = GetPreviewData(chatOption);
                    
                    chat.UpdateCachedPreferences(root.ToJsonString());
                    await _chatRepository.UpdateAsync(chat);
                }
                catch
                {
                    // Ignore parsing errors
                }
            }
        }

        public void Delete(string id)
        {
            var chatOption = _chatOptions.GetById(id);
            if (chatOption == null)
                throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatOption);

            if (chatOption.Protected)
                throw new ApplicationValidationException("Protected chat options cannot be deleted.");

            _chatOptions.Remove(chatOption);

            var json = SerializeSnapshot(chatOption, deleted: true);
            var actionMessage = "Chat option deleted";
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatOption, chatOption.Id, enhanced);
        }

        private void CheckNameUniqueness(string name, string? excludeId = null)
        {
            var all = _chatOptions.GetAll();
            foreach (var item in all)
            {
                if (excludeId != null && item.Id == excludeId) continue;
                if (item.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ApplicationValidationException($"A chat option with the name '{name}' already exists.");
                }
            }
        }

        private JsonObject ParseToObject(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new JsonObject();
            try { return JsonNode.Parse(json) as JsonObject ?? new JsonObject(); }
            catch { return new JsonObject(); }
        }

        private static string SerializeSnapshot(ChatOption chatOption, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = chatOption.Id,
                ["userId"] = chatOption.UserId,
                ["name"] = chatOption.Name,
                ["enabled"] = chatOption.Enabled,
                ["protected"] = chatOption.Protected,
                ["description"] = chatOption.Description,
                ["updatedAt"] = chatOption.UpdatedAt,
                ["payloadJson"] = chatOption.PayloadJson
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
            catch { }
            return snapshotJson;
        }

        private string GenerateBaseUpdatedMessage(ChatOption? previous, ChatOption? current)
        {
            if (previous == null || current == null) return "Chat option updated";
            var changes = new List<string>();
            if (previous.Name != current.Name) changes.Add($"Name updated from '{previous.Name}' to '{current.Name}'");
            if (previous.Enabled != current.Enabled) changes.Add($"Enabled status updated to {(current.Enabled ? "enabled" : "disabled")}");
            if (previous.Description != current.Description) changes.Add("Description updated");
            if (changes.Count == 0) return "Chat option updated";
            return string.Join(", ", changes);
        }

        public string GetPreviewData(ChatOption chatOption)
        {
            JsonObject root;
            try { root = JsonNode.Parse(chatOption.PayloadJson) as JsonObject ?? new JsonObject(); }
            catch { root = new JsonObject(); }

            var preview = new JsonObject();
            foreach (var kv in root)
            {
                if (kv.Key.EndsWith("_options", StringComparison.OrdinalIgnoreCase) || 
                    kv.Key.EndsWith("_help", StringComparison.OrdinalIgnoreCase))
                    continue;

                var filteredValue = FilterMetaFields(kv.Value);
                if (filteredValue != null) preview[kv.Key] = filteredValue.DeepClone();
            }
            return ConvertToMarkdown(preview, "Chat Options");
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
                        continue;

                    var filteredValue = FilterMetaFields(kv.Value);
                    if (filteredValue != null)
                    {
                        var clonedValue = filteredValue.DeepClone();
                        filtered[kv.Key] = clonedValue;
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
                    if (filteredItem != null) filteredArray.Add(filteredItem.DeepClone());
                }
                return filteredArray;
            }
            return node?.DeepClone();
        }
    }
}


