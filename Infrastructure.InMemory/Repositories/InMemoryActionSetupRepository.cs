using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory.Repositories
{
    public class InMemoryActionSetupRepository : IActionSetupRepository
    {
        private readonly List<ActionSetup> _setups = new();

        public Task<ActionSetup?> GetByIdAsync(string id)
        {
            return Task.FromResult(_setups.FirstOrDefault(s => s.Id == id));
        }

        public Task<IEnumerable<ActionSetup>> GetByActionIdAsync(string actionId)
        {
            return Task.FromResult(_setups.Where(s => s.ActionId == actionId).AsEnumerable());
        }

        public Task AddAsync(ActionSetup setup)
        {
            _setups.Add(setup);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ActionSetup setup)
        {
            var existing = _setups.FirstOrDefault(s => s.Id == setup.Id);
            if (existing != null)
            {
                _setups.Remove(existing);
                _setups.Add(setup);
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            var existing = _setups.FirstOrDefault(s => s.Id == id);
            if (existing != null)
            {
                _setups.Remove(existing);
            }
            return Task.CompletedTask;
        }
    }
}
