using Application.Actions;
using Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory.Repositories
{
    public class InMemoryApiServiceRepository : IApiServiceRepository
    {
        private readonly List<ApiService> _services = new();

        public Task<ApiService?> GetByIdAsync(string id)
        {
            return Task.FromResult(_services.FirstOrDefault(s => s.Id == id));
        }

        public Task<IEnumerable<ApiService>> GetByActionSetupIdAsync(string actionSetupId)
        {
            return Task.FromResult(_services.Where(s => s.ActionSetupId == actionSetupId));
        }

        public Task AddAsync(ApiService service)
        {
            _services.Add(service);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ApiService service)
        {
            var index = _services.FindIndex(s => s.Id == service.Id);
            if (index != -1)
            {
                _services[index] = service;
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            _services.RemoveAll(s => s.Id == id);
            return Task.CompletedTask;
        }
    }
}

