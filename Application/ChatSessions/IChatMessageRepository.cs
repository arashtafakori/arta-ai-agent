using Domain;
using System.Collections.Generic;

namespace Application
{
    public interface IChatMessageRepository
    {
        IEnumerable<ChatMessage> GetByChatSessionId(string chatSessionId);
        ChatMessage? GetById(string id);
        void Add(ChatMessage chatMessage);
        void Remove(ChatMessage chatMessage);
        void UpdateInfo(ChatMessage chatMessage);
        void Clear();
        void RemoveByChatSessionId(string chatSessionId);
    }
}
