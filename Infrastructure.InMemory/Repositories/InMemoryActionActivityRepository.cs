using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.InMemory
{
    public class InMemoryActionActivityRepository : IActionActivityRepository
    {
        private readonly List<ActionActivity> _activities = new List<ActionActivity>();

        public Task<ActionActivity?> GetByIdAsync(string id)
        {
            return Task.FromResult(_activities.FirstOrDefault(a => a.Id == id));
        }

        public Task<IEnumerable<ActionActivity>> GetByActionIdAsync(string actionId)
        {
            return Task.FromResult(_activities.Where(a => a.ActionId == actionId).AsEnumerable());
        }

        public Task<IEnumerable<ActionActivity>> GetByChatOptionIdAsync(string chatOptionId)
        {
            return Task.FromResult(_activities.Where(a => a.ChatOptionId == chatOptionId).AsEnumerable());
        }

        public Task<IEnumerable<ActionActivity>> GetByConversationProfileIdAsync(string conversationProfileId)
        {
            return Task.FromResult(_activities.Where(a => a.ConversationProfileId == conversationProfileId).AsEnumerable());
        }

        public Task AddAsync(ActionActivity activity)
        {
            _activities.Add(activity);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(ActionActivity activity)
        {
            var existing = _activities.FirstOrDefault(a => a.Id == activity.Id);
            if (existing != null)
            {
                _activities.Remove(existing);
                _activities.Add(activity);
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            var existing = _activities.FirstOrDefault(a => a.Id == id);
            if (existing != null)
            {
                _activities.Remove(existing);
            }
            return Task.CompletedTask;
        }
    }
}

