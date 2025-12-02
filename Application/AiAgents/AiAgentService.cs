using Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Application;
using System.Text.Json;
using Application.AiModels;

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

        public AiAgent Create(string service, string name, AiAgentConfiguration? configuration, bool isEnabled, int order)
        {
            var configurationJson = configuration != null ? JsonSerializer.Serialize(configuration) : null;
            return Create(service, name, configurationJson, isEnabled, order);
        }

        public AiAgent Create(string service, string name, string? configuration, bool isEnabled, int order)
        {
            // Check for duplicate name
            var existing = _aiAgentRepository.GetByName(name);
            if (existing != null)
                throw new ApplicationValidationException("An AI Agent with this name already exists.");

            if (order <= 0)
            {
                var allAgents = _aiAgentRepository.GetAll().ToList();
                order = allAgents.Any() ? allAgents.Max(a => a.Order) + 1 : 1;
            }

            var aiAgent = AiAgent.Create(service, name, configuration, isEnabled, order);
            _aiAgentRepository.Add(aiAgent);

            var json = SerializeSnapshot(aiAgent);
            var enhanced = AddAction(json, "AI Agent created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiAgent, aiAgent.Id, enhanced);
            return aiAgent;
        }

        public void UpdateInfo(string id, string? service, string? name, string? configuration, bool? isEnabled, int? order)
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

            aiAgent.UpdateInfo(service, name, configuration, isEnabled, order);
            _aiAgentRepository.UpdateInfo(aiAgent);

            var json = SerializeSnapshot(aiAgent);
            var enhanced = AddAction(json, "AI Agent updated");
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
                ["service"] = a.Service,
                ["name"] = a.Name,
                ["configuration"] = a.Configuration,
                ["isEnabled"] = a.IsEnabled,
                ["order"] = a.Order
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

        
    }
}
