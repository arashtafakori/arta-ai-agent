using Application.Actions;
using Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory.Repositories
{
    public class InMemoryApiEndpointRepository : IApiEndpointRepository
    {
        private readonly List<ApiEndpoint> _endpoints = new();

        public Task<ApiEndpoint?> GetByIdAsync(string id)
        {
            return Task.FromResult(_endpoints.FirstOrDefault(s => s.Id == id));
        }

        public Task<IEnumerable<ApiEndpoint>> GetByApiServiceIdAsync(string apiServiceId)
        {
            return Task.FromResult(_endpoints.Where(s => s.ApiServiceId == apiServiceId));
        }

        public Task AddAsync(ApiEndpoint endpoint)
        {
            _endpoints.Add(endpoint);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ApiEndpoint endpoint)
        {
            var index = _endpoints.FindIndex(s => s.Id == endpoint.Id);
            if (index != -1)
            {
                _endpoints[index] = endpoint;
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            _endpoints.RemoveAll(s => s.Id == id);
            return Task.CompletedTask;
        }
    }
}


