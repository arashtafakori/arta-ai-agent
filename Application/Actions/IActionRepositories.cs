using System.Collections.Generic;
using System.Threading.Tasks;
using Domain;

namespace Application.Actions
{
    public interface IActionRepository
    {
        Task<Domain.Action?> GetByIdAsync(string id);
        Task<IEnumerable<Domain.Action>> GetAllAsync();
        Task AddAsync(Domain.Action action);
        Task UpdateAsync(Domain.Action action);
        Task DeleteAsync(string id);
    }

    public interface IActionActivityRepository
    {
        Task<ActionActivity?> GetByIdAsync(string id);
        Task<IEnumerable<ActionActivity>> GetByActionIdAsync(string actionId);
        Task AddAsync(ActionActivity activity);
        Task UpdateAsync(ActionActivity activity);
    }

    public interface IActionActivityLogRepository
    {
        Task<IEnumerable<ActionActivityLog>> GetByActivityIdAsync(string activityId);
        Task AddAsync(ActionActivityLog log);
    }
}

