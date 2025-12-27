using Domain;
using System.Collections.Generic;

namespace Application
{
    public interface IChatSessionRepository
    {
        IEnumerable<ChatSession> GetAll(bool includeActionSessions = false);
        IEnumerable<ChatSession> GetByUserId(string userId, bool includeActionSessions = false);
        ChatSession? GetById(string id);
        void Add(ChatSession chatSession);
        void Remove(ChatSession chatSession);
        void UpdateInfo(ChatSession chatSession);
        void Clear();
    }
}

