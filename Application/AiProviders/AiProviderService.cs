using Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Application;
using System.Text.Json;
using Application.AiConfigurations;

namespace Application
{
    public class AiProviderService
    {
        private readonly IAiProviderRepository _aiProviderRepository;
        private readonly IChronicleClient _chronicleClient;
        private readonly ICurrentUserService _currentUserService;

        public AiProviderService(
            IAiProviderRepository aiProviderRepository,
            IChronicleClient chronicleClient,
            ICurrentUserService currentUserService)
        {
            _aiProviderRepository = aiProviderRepository;
            _chronicleClient = chronicleClient;
            _currentUserService = currentUserService;
        }

        public IEnumerable<AiProvider> List()
        {
            return _aiProviderRepository.GetAll();
        }

        public AiProvider GetById(string id, bool throwIfNotFound = false)
        {
            var aiProvider = _aiProviderRepository.GetById(id);
            if (throwIfNotFound && aiProvider == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.AiProvider);
            return aiProvider!;
        }

        public AiProvider Create(string provider, string name, AiProviderConfiguration? configuration, bool isEnabled, int order)
        {
            var configurationJson = configuration != null ? JsonSerializer.Serialize(configuration) : null;
            return Create(provider, name, configurationJson, isEnabled, order);
        }

        public AiProvider Create(string provider, string name, string? configuration, bool isEnabled, int order)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            // Check for duplicate name
            var existing = _aiProviderRepository.GetByName(name);
            if (existing != null)
                throw new ApplicationValidationException("An AI Provider with this name already exists.");

            if (order <= 0)
            {
                var allProviders = _aiProviderRepository.GetAll().ToList();
                order = allProviders.Any() ? allProviders.Max(a => a.Order) + 1 : 1;
            }

            var aiProvider = AiProvider.Create(profile, provider, name, configuration, isEnabled, order);
            _aiProviderRepository.Add(aiProvider);

            var json = SerializeSnapshot(aiProvider);
            var enhanced = AddAction(json, "AI Provider created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiProvider, aiProvider.Id, enhanced);
            return aiProvider;
        }

        public void UpdateInfo(string id, string? provider, string? name, string? configuration, bool? isEnabled, int? order)
        {
            var aiProvider = _aiProviderRepository.GetById(id);
            if (aiProvider == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.AiProvider);

            // Check for duplicate name if name is being changed
            if (name != null && !string.Equals(aiProvider.Name, name, StringComparison.Ordinal))
            {
                var existing = _aiProviderRepository.GetByName(name);
                if (existing != null && existing.Id != id)
                    throw new ApplicationValidationException("An AI Provider with this name already exists.");
            }

            aiProvider.UpdateInfo(provider, name, configuration, isEnabled, order);
            _aiProviderRepository.UpdateInfo(aiProvider);

            var json = SerializeSnapshot(aiProvider);
            var enhanced = AddAction(json, "AI Provider updated");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiProvider, aiProvider.Id, enhanced);
        }

        public void Delete(string id)
        {
            var aiProvider = _aiProviderRepository.GetById(id);
            if (aiProvider == null) return;

            _aiProviderRepository.Remove(aiProvider);

            var json = SerializeSnapshot(aiProvider, deleted: true);
            var enhanced = AddAction(json, "AI Provider deleted");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.AiProvider, aiProvider.Id, enhanced);
        }

        private static string SerializeSnapshot(AiProvider a, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = a.Id,
                ["provider"] = a.Provider,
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
