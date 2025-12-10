using System.Collections.Generic;
using Domain;

namespace Application
{
    public interface IConversationTagRepository
    {
        ConversationTag? GetById(string id);
        ConversationTag? GetByComposite(string entityName, string tagType, string tagName);
        IEnumerable<ConversationTag> GetForScope(string entityName, string tagType);
        IEnumerable<ConversationTag> Search(string entityName, string tagType, string query, int? limit = null);
        void Add(ConversationTag tag);
        void Update(ConversationTag tag);
        void Remove(ConversationTag tag);
        void Clear();
    }
}


