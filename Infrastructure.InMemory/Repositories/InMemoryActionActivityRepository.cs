using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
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
            var matches = _activities.Where(a => string.Equals(ExtractSetupField(a.Setup, "ChatOptionId"), chatOptionId));
            return Task.FromResult(matches.AsEnumerable());
        }

        public Task<IEnumerable<ActionActivity>> GetByConversationProfileIdAsync(string conversationProfileId)
        {
            var matches = _activities.Where(a => string.Equals(ExtractSetupField(a.Setup, "ConversationProfileId"), conversationProfileId));
            return Task.FromResult(matches.AsEnumerable());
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

        private static string? ExtractSetupField(string? setupJson, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(setupJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(setupJson);
                if (doc.RootElement.TryGetProperty(fieldName, out var value) && value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
            catch
            {
                // Ignore parsing errors for in-memory filtering
            }
            return null;
        }
    }
}

