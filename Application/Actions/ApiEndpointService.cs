using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain;
using Artasoft.Utils.Application;

namespace Application.Actions
{
    public class ApiEndpointService
    {
        private readonly IApiEndpointRepository _apiEndpointRepository;
        private readonly IChronicleClient _chronicleClient;
        private readonly Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> _localizer;

        public ApiEndpointService(
            IApiEndpointRepository apiEndpointRepository,
            IChronicleClient chronicleClient,
            Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> localizer)
        {
            _apiEndpointRepository = apiEndpointRepository;
            _chronicleClient = chronicleClient;
            _localizer = localizer;
        }

        public async Task<IEnumerable<ApiEndpoint>> ListByApiServiceIdAsync(string apiServiceId)
        {
            return await _apiEndpointRepository.GetByApiServiceIdAsync(apiServiceId);
        }

        public async Task<ApiEndpoint> CreateAsync(string apiServiceId, string name, string? description, string type, string? definition)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ApplicationValidationException("Api endpoint name is required");
            }
            if (name.Length > DomainConstraints.ApiEndpointEntity.NameMaxLength)
            {
                throw new ApplicationValidationException($"Api endpoint name must be {DomainConstraints.ApiEndpointEntity.NameMaxLength} characters or fewer");
            }
            if (!string.IsNullOrWhiteSpace(description) && description.Length > DomainConstraints.ApiEndpointEntity.DescriptionMaxLength)
            {
                throw new ApplicationValidationException($"Api endpoint description must be {DomainConstraints.ApiEndpointEntity.DescriptionMaxLength} characters or fewer");
            }
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ApplicationValidationException("Api endpoint type is required");
            }

            var existing = await _apiEndpointRepository.GetByApiServiceIdAsync(apiServiceId);
            if (existing.Any(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Api endpoint name must be unique per api service");
            }

            var endpoint = ApiEndpoint.Create(apiServiceId, name, description, type, definition);
            await _apiEndpointRepository.AddAsync(endpoint);

            var json = SerializeSnapshot(endpoint);
            var enhanced = AddAction(json, _localizer["ApiEndpointCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ApiEndpoint, endpoint.Id, enhanced);

            return endpoint;
        }

        public async Task UpdateAsync(string id, string name, string? description, string type, string? definition)
        {
            var endpoint = await _apiEndpointRepository.GetByIdAsync(id);
            if (endpoint == null) throw new EntityNotFoundApplicationException("Api endpoint not found");

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ApplicationValidationException("Api endpoint name is required");
            }
            if (name.Length > DomainConstraints.ApiEndpointEntity.NameMaxLength)
            {
                throw new ApplicationValidationException($"Api endpoint name must be {DomainConstraints.ApiEndpointEntity.NameMaxLength} characters or fewer");
            }
            if (!string.IsNullOrWhiteSpace(description) && description.Length > DomainConstraints.ApiEndpointEntity.DescriptionMaxLength)
            {
                throw new ApplicationValidationException($"Api endpoint description must be {DomainConstraints.ApiEndpointEntity.DescriptionMaxLength} characters or fewer");
            }
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ApplicationValidationException("Api endpoint type is required");
            }

            var existing = await _apiEndpointRepository.GetByApiServiceIdAsync(endpoint.ApiServiceId);
            if (existing.Any(s => s.Id != id && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Api endpoint name must be unique per api service");
            }

            endpoint.Update(name, description, type, definition);
            await _apiEndpointRepository.UpdateAsync(endpoint);

            var json = SerializeSnapshot(endpoint);
            var enhanced = AddAction(json, _localizer["ApiEndpointUpdated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ApiEndpoint, endpoint.Id, enhanced);
        }

        public async Task DeleteAsync(string id)
        {
            var endpoint = await _apiEndpointRepository.GetByIdAsync(id);
            if (endpoint == null) return;

            await _apiEndpointRepository.DeleteAsync(id);

            var json = SerializeSnapshot(endpoint, deleted: true);
            var enhanced = AddAction(json, _localizer["ApiEndpointDeleted"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ApiEndpoint, endpoint.Id, enhanced);
        }

        private static string SerializeSnapshot(ApiEndpoint endpoint, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = endpoint.Id,
                ["apiServiceId"] = endpoint.ApiServiceId,
                ["name"] = endpoint.Name,
                ["description"] = endpoint.Description,
                ["type"] = endpoint.Type,
                ["definition"] = endpoint.Definition,
                ["createdAt"] = endpoint.CreatedAt,
                ["updatedAt"] = endpoint.UpdatedAt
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


