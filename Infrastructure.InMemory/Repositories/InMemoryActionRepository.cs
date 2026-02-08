using Application.Actions;
using Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory.Repositories
{
    public class InMemoryActionRepository : IActionRepository
    {
        private readonly List<Domain.Action> _actions = new();

        public Task<Domain.Action?> GetByIdAsync(string id)
        {
            return Task.FromResult(_actions.FirstOrDefault(s => s.Id == id));
        }

        public Task<IEnumerable<Domain.Action>> GetByActionCategoryIdAsync(string actionCategoryId)
        {
            return Task.FromResult(_actions.Where(s => s.ActionCategoryId == actionCategoryId).AsEnumerable());
        }

        public Task AddAsync(Domain.Action action)
        {
            _actions.Add(action);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Domain.Action action)
        {
            var existing = _actions.FirstOrDefault(s => s.Id == action.Id);
            if (existing != null)
            {
                _actions.Remove(existing);
                _actions.Add(action);
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            var existing = _actions.FirstOrDefault(s => s.Id == id);
            if (existing != null)
            {
                _actions.Remove(existing);
            }
            return Task.CompletedTask;
        }
    }
}
