using System.Collections.Generic;
using System.Threading.Tasks;
using Domain;
using ChatEntity = Domain.Chat;

namespace Application.Chat
{
    public interface IChatRepository
    {
        Task<ChatEntity?> GetByIdAsync(string id);
        Task<ChatEntity?> GetGeneralChatByUserIdAsync(string userId);
        Task<ChatEntity?> GetSpecificChatByUserIdAndProviderIdAsync(string userId, string providerId);
        Task<IEnumerable<ChatEntity>> GetByChatOptionIdAsync(string chatOptionId);
        Task<IEnumerable<ChatEntity>> GetByConversationProfileIdAsync(string conversationProfileId);
        Task AddAsync(ChatEntity chat);
        Task UpdateAsync(ChatEntity chat);
    }
}

