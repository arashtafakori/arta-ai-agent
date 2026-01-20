using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Chat;
using Domain;

namespace Infrastructure.InMemory.Repositories
{
    public class InMemoryChatRepository : IChatRepository
    {
        private readonly List<Chat> _chats = new List<Chat>();

        public Task<Chat?> GetByIdAsync(string id)
        {
            return Task.FromResult(_chats.FirstOrDefault(c => c.Id == id));
        }

        public Task<Chat?> GetGeneralChatByUserIdAsync(string userId)
        {
            return Task.FromResult(_chats.FirstOrDefault(c => c.UserId == userId && c.ChatMode == "general"));
        }

        public Task<Chat?> GetSpecificChatByUserIdAndProviderIdAsync(string userId, string providerId)
        {
            return Task.FromResult(_chats.FirstOrDefault(c => c.UserId == userId && c.ChatMode == "specific" && c.ProviderId == providerId));
        }

        public Task<IEnumerable<Chat>> GetByChatOptionIdAsync(string chatOptionId)
        {
            return Task.FromResult(_chats.Where(c => c.ChatOptionId == chatOptionId).AsEnumerable());
        }

        public Task<IEnumerable<Chat>> GetByConversationProfileIdAsync(string conversationProfileId)
        {
            return Task.FromResult(_chats.Where(c => c.ConversationProfileId == conversationProfileId).AsEnumerable());
        }

        public Task AddAsync(Chat chat)
        {
            _chats.Add(chat);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Chat chat)
        {
            var existing = _chats.FirstOrDefault(c => c.Id == chat.Id);
            if (existing != null)
            {
                _chats.Remove(existing);
                _chats.Add(chat);
            }
            return Task.CompletedTask;
        }
    }
}

