using System.Collections.Generic;
using Domain;

namespace Application
{
    public interface IConversationProfileRepository
    {
        IEnumerable<ConversationProfile> GetAll();
        ConversationProfile? GetById(string id);
        void Add(ConversationProfile profile);
        void Update(ConversationProfile profile);
        void Remove(ConversationProfile profile);
        void Clear();
    }
}





