using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory
{
    public class InMemoryActionRepository : IActionRepository
    {
        private readonly List<Artasoft.ActionFramework.Domain.Action> _actions = new List<Artasoft.ActionFramework.Domain.Action>();

        public Task<Artasoft.ActionFramework.Domain.Action?> GetByIdAsync(string id)
        {
            return Task.FromResult(_actions.FirstOrDefault(a => a.Id == id));
        }

        public Task<IEnumerable<Artasoft.ActionFramework.Domain.Action>> GetAllAsync()
        {
            return Task.FromResult(_actions.AsEnumerable());
        }

        public Task AddAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            _actions.Add(action);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Artasoft.ActionFramework.Domain.Action action)
        {
            var existing = _actions.FirstOrDefault(a => a.Id == action.Id);
            if (existing != null)
            {
                _actions.Remove(existing);
                _actions.Add(action);
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            var existing = _actions.FirstOrDefault(a => a.Id == id);
            if (existing != null)
            {
                _actions.Remove(existing);
            }
            return Task.CompletedTask;
        }
    }
}

