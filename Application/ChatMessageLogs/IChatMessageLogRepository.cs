using Domain;
using System.Collections.Generic;

namespace Application.ChatMessageLogs
{
    public interface IChatMessageLogRepository
    {
        void Add(ChatMessageLog log);
        void Update(ChatMessageLog log);
        ChatMessageLog? GetById(string id);
        IEnumerable<ChatMessageLog> GetByChatSessionId(string chatSessionId);
        IEnumerable<ChatMessageLog> GetByMessageId(string messageId);
        void RemoveByChatSessionId(string chatSessionId);
        void RemoveByMessageId(string messageId);
    }
}

