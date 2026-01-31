using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain;
using Artasoft.Utils.Application;

namespace Application.Actions
{
    public class ApiServiceService
    {
        private readonly IApiServiceRepository _apiServiceRepository;
        private readonly IChronicleClient _chronicleClient;
        private readonly Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> _localizer;

        public ApiServiceService(
            IApiServiceRepository apiServiceRepository,
            IChronicleClient chronicleClient,
            Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> localizer)
        {
            _apiServiceRepository = apiServiceRepository;
            _chronicleClient = chronicleClient;
            _localizer = localizer;
        }

        public async Task<IEnumerable<ApiService>> ListByActionSetupIdAsync(string actionSetupId)
        {
            return await _apiServiceRepository.GetByActionSetupIdAsync(actionSetupId);
        }

        public async Task<ApiService> CreateAsync(string actionSetupId, string name, string? description, string baseUrl)
        {
            var existing = await _apiServiceRepository.GetByActionSetupIdAsync(actionSetupId);
            if (existing.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Api service name must be unique per action setup");
            }
            if (existing.Any(s => string.Equals(s.BaseUrl, baseUrl, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Api service base URL must be unique per action setup");
            }

            var service = ApiService.Create(actionSetupId, name, description, baseUrl);
            await _apiServiceRepository.AddAsync(service);

            var json = SerializeSnapshot(service);
            var enhanced = AddAction(json, _localizer["ApiServiceCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ApiService, service.Id, enhanced);

            return service;
        }

        public async Task UpdateAsync(string id, string name, string? description, string baseUrl)
        {
            var service = await _apiServiceRepository.GetByIdAsync(id);
            if (service == null) throw new EntityNotFoundApplicationException("Api service not found");

            var existing = await _apiServiceRepository.GetByActionSetupIdAsync(service.ActionSetupId);
            if (existing.Any(s => s.Id != id && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Api service name must be unique per action setup");
            }
            if (existing.Any(s => s.Id != id && string.Equals(s.BaseUrl, baseUrl, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Api service base URL must be unique per action setup");
            }

            service.Update(name, description, baseUrl);
            await _apiServiceRepository.UpdateAsync(service);

            var json = SerializeSnapshot(service);
            var enhanced = AddAction(json, _localizer["ApiServiceUpdated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ApiService, service.Id, enhanced);
        }

        public async Task DeleteAsync(string id)
        {
            var service = await _apiServiceRepository.GetByIdAsync(id);
            if (service == null) return;

            await _apiServiceRepository.DeleteAsync(id);

            var json = SerializeSnapshot(service, deleted: true);
            var enhanced = AddAction(json, _localizer["ApiServiceDeleted"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ApiService, service.Id, enhanced);
        }

        private static string SerializeSnapshot(ApiService service, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = service.Id,
                ["actionSetupId"] = service.ActionSetupId,
                ["name"] = service.Name,
                ["description"] = service.Description,
                ["baseUrl"] = service.BaseUrl,
                ["createdAt"] = service.CreatedAt,
                ["updatedAt"] = service.UpdatedAt
            };
            if (deleted)
            {
                payload["deleted"] = true;
            }
            return System.Text.Json.JsonSerializer.Serialize(payload);
        }

        private static string AddAction(string snapshotJson, string actionMessage)
        {
            try
            {
                var snapshot = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(snapshotJson);
                if (snapshot != null)
                {
                    snapshot["action"] = actionMessage;
                    return System.Text.Json.JsonSerializer.Serialize(snapshot);
                }
            }
            catch { }
            return snapshotJson;
        }
    }
}

