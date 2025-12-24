using Domain;
using System.Collections.Generic;

namespace Application
{
    public interface IChatSessionRepository
    {
        IEnumerable<ChatSession> GetAll();
        IEnumerable<ChatSession> GetByUserId(string userId);
        ChatSession? GetById(string id);
        void Add(ChatSession chatSession);
        void Remove(ChatSession chatSession);
        void UpdateInfo(ChatSession chatSession);
        void Clear();
    }
}

