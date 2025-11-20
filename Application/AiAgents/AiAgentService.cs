using Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Application;
using System.Text.Json;

namespace Application
{
    public class AiAgentService
    {
        private readonly IAiAgentRepository _aiAgentRepository;
        private readonly IChronicleClient _chronicleClient;

        public AiAgentService(
            IAiAgentRepository aiAgentRepository,
            IChronicleClient chronicleClient)
        {
            _aiAgentRepository = aiAgentRepository;
            _chronicleClient = chronicleClient;
        }

        public IEnumerable<AiAgent> List()
        {
            return _aiAgentRepository.GetAll();
        }

        public AiAgent GetById(string id, bool throwIfNotFound = false)
        {
            var aiAgent = _aiAgentRepository.GetById(id);
            if (throwIfNotFound && aiAgent == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.AiAgent);
            return aiAgent!;
        }

        public AiAgent Create(string name, string? apiKey, bool isEnabled)
        {
            // Check for duplicate name
            var existing = _aiAgentRepository.GetByName(name);
            if (existing != null)
                throw new ApplicationValidationException("An AI Agent with this name already exists.");

            var aiAgent = AiAgent.Create(name, apiKey, isEnabled);
            _aiAgentRepository.Add(aiAgent);

            var json = SerializeSnapshot(aiAgent);
            var enhanced = AddAction(json, "AI Agent created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiAgent, aiAgent.Id, enhanced);
            return aiAgent;
        }

        public void UpdateInfo(string id, string? name, string? apiKey, bool? isEnabled)
        {
            var aiAgent = _aiAgentRepository.GetById(id);
            if (aiAgent == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.AiAgent);

            // Check for duplicate name if name is being changed
            if (name != null && !string.Equals(aiAgent.Name, name, StringComparison.Ordinal))
            {
                var existing = _aiAgentRepository.GetByName(name);
                if (existing != null && existing.Id != id)
                    throw new ApplicationValidationException("An AI Agent with this name already exists.");
            }

            var prevName = aiAgent.Name;
            var prevApiKey = aiAgent.ApiKey;
            var prevIsEnabled = aiAgent.IsEnabled;

            aiAgent.UpdateInfo(name, apiKey, isEnabled);
            _aiAgentRepository.UpdateInfo(aiAgent);

            var changeType = DetermineChangeType(prevName, aiAgent.Name, prevApiKey, aiAgent.ApiKey, prevIsEnabled, aiAgent.IsEnabled);
            var json = SerializeSnapshot(aiAgent);
            var actionMessage = MapActionToMessage(changeType, prevName, aiAgent.Name, prevApiKey, aiAgent.ApiKey, prevIsEnabled, aiAgent.IsEnabled);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiAgent, aiAgent.Id, enhanced);
        }

        public void Delete(string id)
        {
            var aiAgent = _aiAgentRepository.GetById(id);
            if (aiAgent == null) return;

            _aiAgentRepository.Remove(aiAgent);

            var json = SerializeSnapshot(aiAgent, deleted: true);
            var enhanced = AddAction(json, "AI Agent deleted");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiAgent, aiAgent.Id, enhanced);
        }

        private static string SerializeSnapshot(AiAgent a, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = a.Id,
                ["name"] = a.Name,
                ["apiKey"] = a.ApiKey,
                ["isEnabled"] = a.IsEnabled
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

        private enum AiAgentChangeType
        {
            Updated,
            NameUpdated,
            ApiKeyUpdated,
            IsEnabledUpdated
        }

        private static AiAgentChangeType DetermineChangeType(
            string prevName, string currName,
            string? prevApiKey, string? currApiKey,
            bool prevIsEnabled, bool currIsEnabled)
        {
            var changes = new List<string>();
            if (!string.Equals(prevName, currName, StringComparison.Ordinal)) changes.Add("name");
            if (!string.Equals(prevApiKey ?? string.Empty, currApiKey ?? string.Empty, StringComparison.Ordinal)) changes.Add("apiKey");
            if (prevIsEnabled != currIsEnabled) changes.Add("isEnabled");

            if (changes.Count == 1)
            {
                return changes[0] switch
                {
                    "name" => AiAgentChangeType.NameUpdated,
                    "apiKey" => AiAgentChangeType.ApiKeyUpdated,
                    "isEnabled" => AiAgentChangeType.IsEnabledUpdated,
                    _ => AiAgentChangeType.Updated
                };
            }
            return AiAgentChangeType.Updated;
        }

        private string MapActionToMessage(
            AiAgentChangeType changeType,
            string prevName, string currName,
            string? prevApiKey, string? currApiKey,
            bool prevIsEnabled, bool currIsEnabled)
        {
            return changeType switch
            {
                AiAgentChangeType.NameUpdated => $"AI Agent name updated from \"{prevName}\" to \"{currName}\"",
                AiAgentChangeType.ApiKeyUpdated => prevApiKey == null ? "AI Agent API key set" : (currApiKey == null ? "AI Agent API key cleared" : "AI Agent API key updated"),
                AiAgentChangeType.IsEnabledUpdated => $"AI Agent enabled status updated from {(prevIsEnabled ? "enabled" : "disabled")} to {(currIsEnabled ? "enabled" : "disabled")}",
                _ => "AI Agent updated"
            };
        }
    }
}
