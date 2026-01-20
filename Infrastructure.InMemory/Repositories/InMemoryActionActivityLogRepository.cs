using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory
{
    public class InMemoryActionActivityLogRepository : IActionActivityLogRepository
    {
        private readonly List<ActionActivityLog> _logs = new List<ActionActivityLog>();

        public Task<IEnumerable<ActionActivityLog>> GetByActivityIdAsync(string activityId)
        {
            return Task.FromResult(_logs.Where(l => l.ActionActivityId == activityId).AsEnumerable());
        }

        public Task AddAsync(ActionActivityLog log)
        {
            _logs.Add(log);
            return Task.CompletedTask;
        }

        public Task DeleteByActivityIdAsync(string activityId)
        {
            _logs.RemoveAll(l => l.ActionActivityId == activityId);
            return Task.CompletedTask;
        }
    }
}

