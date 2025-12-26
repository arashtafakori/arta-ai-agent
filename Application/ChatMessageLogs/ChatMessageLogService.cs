using Domain;
using System.Collections.Generic;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Application.ChatMessageLogs
{
    public class ChatMessageLogService
    {
        private readonly IChatMessageLogRepository _repository;
        private readonly ICurrentUserService _currentUserService;

        public ChatMessageLogService(IChatMessageLogRepository repository, ICurrentUserService currentUserService)
        {
            _repository = repository;
            _currentUserService = currentUserService;
        }

        public void Add(ChatMessageLog log)
        {
            if (string.IsNullOrWhiteSpace(log.Id))
                log.Id = NanoId.NewNanoId();
            
            if (string.IsNullOrWhiteSpace(log.Profile))
                log.Profile = _currentUserService.Profile ?? string.Empty;

            if (string.IsNullOrWhiteSpace(log.UserId))
                log.UserId = _currentUserService.UserId;

            _repository.Add(log);
        }

        public void Update(ChatMessageLog log)
        {
            _repository.Update(log);
        }

        public ChatMessageLog? GetById(string id)
        {
            return _repository.GetById(id);
        }

        public IEnumerable<ChatMessageLog> GetByChatSessionId(string chatSessionId)
        {
            return _repository.GetByChatSessionId(chatSessionId);
        }

        public IEnumerable<ChatMessageLog> GetByMessageId(string messageId)
        {
            return _repository.GetByMessageId(messageId);
        }

        public void RemoveByChatSessionId(string chatSessionId)
        {
            _repository.RemoveByChatSessionId(chatSessionId);
        }

        public void RemoveByMessageId(string messageId)
        {
            _repository.RemoveByMessageId(messageId);
        }
    }
}

