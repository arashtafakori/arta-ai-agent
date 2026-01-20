using System.Collections.Generic;
using System.Threading.Tasks;
using Domain;

namespace Application
{
    public interface IConversationProfileRepository
    {
        IEnumerable<ConversationProfile> GetAll();
        ConversationProfile? GetById(string id);
        Task<ConversationProfile?> GetByIdAsync(string id);
        void Add(ConversationProfile profile);
        void Update(ConversationProfile profile);
        void Remove(ConversationProfile profile);
        void Clear();
    }
}





