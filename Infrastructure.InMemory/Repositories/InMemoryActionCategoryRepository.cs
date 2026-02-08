using Application.Actions;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory
{
    public class InMemoryActionCategoryRepository : IActionCategoryRepository
    {
        private readonly List<Domain.ActionCategory> _actionCategories = new List<Domain.ActionCategory>();

        public Task<Domain.ActionCategory?> GetByIdAsync(string id)
        {
            return Task.FromResult(_actionCategories.FirstOrDefault(a => a.Id == id));
        }

        public Task<IEnumerable<Domain.ActionCategory>> GetAllAsync()
        {
            return Task.FromResult(_actionCategories.AsEnumerable());
        }

        public Task AddAsync(Domain.ActionCategory actionCategory)
        {
            _actionCategories.Add(actionCategory);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Domain.ActionCategory actionCategory)
        {
            var existing = _actionCategories.FirstOrDefault(a => a.Id == actionCategory.Id);
            if (existing != null)
            {
                _actionCategories.Remove(existing);
                _actionCategories.Add(actionCategory);
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            var existing = _actionCategories.FirstOrDefault(a => a.Id == id);
            if (existing != null)
            {
                _actionCategories.Remove(existing);
            }
            return Task.CompletedTask;
        }
    }
}

