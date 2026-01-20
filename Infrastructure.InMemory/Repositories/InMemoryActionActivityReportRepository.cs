using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory
{
    public class InMemoryActionActivityReportRepository : IActionActivityReportRepository
    {
        private readonly List<ActionActivityReport> _reports = new List<ActionActivityReport>();

        public Task<ActionActivityReport?> GetByActivityIdAsync(string activityId)
        {
            return Task.FromResult(_reports.FirstOrDefault(r => r.ActionActivityId == activityId));
        }

        public Task AddAsync(ActionActivityReport report)
        {
            _reports.Add(report);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ActionActivityReport report)
        {
            var existing = _reports.FirstOrDefault(r => r.ActionActivityId == report.ActionActivityId);
            if (existing != null)
            {
                _reports.Remove(existing);
                _reports.Add(report);
            }
            return Task.CompletedTask;
        }

        public Task DeleteByActivityIdAsync(string activityId)
        {
            _reports.RemoveAll(r => r.ActionActivityId == activityId);
            return Task.CompletedTask;
        }
    }
}

