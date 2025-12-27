using Domain;
using System.Collections.Generic;
using System.Linq;
using Application;
using Infrastructure.InMemory.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory
{
    public class InMemoryChatMessageRepository : AiAgentInMemoryRepositoryBase, IChatMessageRepository
    {
        private readonly ICurrentUserService _currentUserService;

        public InMemoryChatMessageRepository(string databaseName, ICurrentUserService currentUserService) : base(databaseName)
        {
            _currentUserService = currentUserService;
        }

        public IEnumerable<ChatMessage> GetByChatSessionId(string chatSessionId)
        {
            _db.Database.EnsureCreated();
            return _db.ChatMessages.AsNoTracking()
                .Where(m => m.ChatSessionId == chatSessionId)
                .OrderBy(m => m.SentAt)
                .Select(m => new ChatMessage(
                    m.Id,
                    m.UserId,
                    m.ChatSessionId,
                    m.Sender == "User" ? MessageSender.User : MessageSender.AI,
                    m.Content,
                    m.SentAt,
                    m.IsError,
                    m.ErrorDetails,
                    m.LogId,
                    m.VersionId,
                    m.UpdatedAt
                ))
                .ToList();
        }

        public ChatMessage? GetById(string id)
        {
            _db.Database.EnsureCreated();
            var m = _db.ChatMessages.AsNoTracking().FirstOrDefault(x => x.Id == id);
            return m == null ? null : new ChatMessage(
                m.Id,
                m.UserId,
                m.ChatSessionId,
                m.Sender == "User" ? MessageSender.User : MessageSender.AI,
                m.Content,
                m.SentAt,
                m.IsError,
                m.ErrorDetails,
                m.LogId,
                m.VersionId,
                m.UpdatedAt
            );
        }

        public void Add(ChatMessage chatMessage)
        {
            _db.Database.EnsureCreated();
            _db.ChatMessages.Add(new ChatMessageEntity
            {
                Id = chatMessage.Id,
                UserId = chatMessage.UserId,
                ChatSessionId = chatMessage.ChatSessionId,
                Sender = chatMessage.Sender.ToString(),
                Content = chatMessage.Content,
                SentAt = chatMessage.SentAt,
                IsError = chatMessage.IsError,
                ErrorDetails = chatMessage.ErrorDetails,
                LogId = chatMessage.LogId,
                VersionId = chatMessage.VersionId,
                UpdatedAt = chatMessage.UpdatedAt
            });
            _db.SaveChanges();
        }

        public void Remove(ChatMessage chatMessage)
        {
            _db.Database.EnsureCreated();

            // Remove logs
            var logs = _db.ChatMessageLogs.Where(l => l.MessageId == chatMessage.Id).ToList();
            if (logs.Any()) _db.ChatMessageLogs.RemoveRange(logs);

            var entity = _db.ChatMessages.Local.FirstOrDefault(e => e.Id == chatMessage.Id) ?? new ChatMessageEntity { Id = chatMessage.Id };
            if (_db.Entry(entity).State == EntityState.Detached)
            {
                _db.Attach(entity);
            }
            _db.ChatMessages.Remove(entity);
            _db.SaveChanges();
        }

        public void UpdateInfo(ChatMessage chatMessage)
        {
            _db.Database.EnsureCreated();
            var entity = _db.ChatMessages.FirstOrDefault(e => e.Id == chatMessage.Id);
            if (entity == null) return;
            entity.Content = chatMessage.Content;
            entity.IsError = chatMessage.IsError;
            entity.ErrorDetails = chatMessage.ErrorDetails;
            entity.LogId = chatMessage.LogId;
            entity.VersionId = chatMessage.VersionId;
            entity.UpdatedAt = chatMessage.UpdatedAt;
            _db.SaveChanges();
        }

        public void Clear()
        {
            _db.ChatMessages.RemoveRange(_db.ChatMessages);
            _db.ChatMessageLogs.RemoveRange(_db.ChatMessageLogs);
            _db.SaveChanges();
        }

        public void RemoveByChatSessionId(string chatSessionId)
        {
            _db.Database.EnsureCreated();
            
            // Remove logs
            var logs = _db.ChatMessageLogs.Where(l => l.ChatSessionId == chatSessionId).ToList();
            if (logs.Any()) _db.ChatMessageLogs.RemoveRange(logs);

            var messages = _db.ChatMessages.Where(m => m.ChatSessionId == chatSessionId).ToList();
            _db.ChatMessages.RemoveRange(messages);
            _db.SaveChanges();
        }
    }
}