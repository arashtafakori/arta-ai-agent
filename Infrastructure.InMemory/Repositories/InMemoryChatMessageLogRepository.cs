using Domain;
using System.Collections.Generic;
using System.Linq;
using Application.ChatMessageLogs;
using Infrastructure.InMemory.Data;
using Microsoft.EntityFrameworkCore;
using Application;

namespace Infrastructure.InMemory
{
    public class InMemoryChatMessageLogRepository : AiAgentInMemoryRepositoryBase, IChatMessageLogRepository
    {
        private readonly ICurrentUserService _currentUserService;

        public InMemoryChatMessageLogRepository(string databaseName, ICurrentUserService currentUserService) : base(databaseName)
        {
            _currentUserService = currentUserService;
        }

        public void Add(ChatMessageLog log)
        {
            _db.Database.EnsureCreated();
            _db.ChatMessageLogs.Add(MapToEntity(log));
            _db.SaveChanges();
        }

        public void Update(ChatMessageLog log)
        {
            _db.Database.EnsureCreated();
            var existing = _db.ChatMessageLogs.FirstOrDefault(x => x.Id == log.Id);
            if (existing != null)
            {
                // Update the entity fields
                existing.MessageId = log.MessageId;
                existing.ProviderId = log.ProviderId;
                existing.ProviderName = log.ProviderName;
                existing.ModelId = log.ModelId;
                existing.ModelName = log.ModelName;
                existing.ModelVersion = log.ModelVersion;
                existing.SystemMessage = log.SystemMessage;
                existing.ChatOptionMarkdown = log.ChatOptionMarkdown;
                existing.ConversationProfileMarkdown = log.ConversationProfileMarkdown;
                existing.UserMessage = log.UserMessage;
                existing.MessageType = log.MessageType.ToString();
                existing.ParentLogId = log.ParentLogId;
                existing.ChatMessageLogRefId = log.ChatMessageLogRefId;
                existing.IsSuccessful = log.IsSuccessful;
                existing.ResultContent = log.ResultContent;
                existing.ErrorMessage = log.ErrorMessage;
                existing.InputTokens = log.InputTokens;
                existing.OutputTokens = log.OutputTokens;
                existing.TotalTokens = log.TotalTokens;
                existing.ExecutionDurationMs = log.ExecutionDurationMs;
                existing.RawBodyResponse = log.RawBodyResponse;
                existing.RawBodyRequest = log.RawBodyRequest;

                _db.SaveChanges();
            }
        }

        public ChatMessageLog? GetById(string id)
        {
            _db.Database.EnsureCreated();
            var m = _db.ChatMessageLogs.AsNoTracking().FirstOrDefault(x => x.Id == id);
            return m == null ? null : MapToDomain(m);
        }

        public IEnumerable<ChatMessageLog> GetByChatSessionId(string chatSessionId)
        {
            _db.Database.EnsureCreated();
            return _db.ChatMessageLogs.AsNoTracking()
                .Where(m => m.ChatSessionId == chatSessionId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => MapToDomain(m))
                .ToList();
        }

        public IEnumerable<ChatMessageLog> GetByMessageId(string messageId)
        {
            _db.Database.EnsureCreated();
            return _db.ChatMessageLogs.AsNoTracking()
                .Where(m => m.MessageId == messageId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => MapToDomain(m))
                .ToList();
        }

        public void RemoveByChatSessionId(string chatSessionId)
        {
            _db.Database.EnsureCreated();
            var toRemove = _db.ChatMessageLogs.Where(m => m.ChatSessionId == chatSessionId).ToList();
            if (toRemove.Any())
            {
                _db.ChatMessageLogs.RemoveRange(toRemove);
                _db.SaveChanges();
            }
        }

        public void RemoveByMessageId(string messageId)
        {
            _db.Database.EnsureCreated();
            var toRemove = _db.ChatMessageLogs.Where(m => m.MessageId == messageId).ToList();
            if (toRemove.Any())
            {
                _db.ChatMessageLogs.RemoveRange(toRemove);
                _db.SaveChanges();
            }
        }

        private static ChatMessageLog MapToDomain(ChatMessageLogEntity m)
        {
            return new ChatMessageLog
            {
                Id = m.Id,
                ChatSessionId = m.ChatSessionId,
                MessageId = m.MessageId,
                UserId = m.UserId,
                ProviderId = m.ProviderId,
                ProviderName = m.ProviderName,
                ModelId = m.ModelId,
                ModelName = m.ModelName,
                ModelVersion = m.ModelVersion,
                SystemMessage = m.SystemMessage,
                ChatOptionMarkdown = m.ChatOptionMarkdown,
                ConversationProfileMarkdown = m.ConversationProfileMarkdown,
                UserMessage = m.UserMessage,
                MessageType = m.MessageType == "Request" ? LogMessageType.Request : LogMessageType.Response,
                ParentLogId = m.ParentLogId,
                ChatMessageLogRefId = m.ChatMessageLogRefId,
                IsSuccessful = m.IsSuccessful,
                ResultContent = m.ResultContent,
                ErrorMessage = m.ErrorMessage,
                InputTokens = m.InputTokens,
                OutputTokens = m.OutputTokens,
                TotalTokens = m.TotalTokens,
                ExecutionDurationMs = m.ExecutionDurationMs,
                CreatedAt = m.CreatedAt,
                RawBodyResponse = m.RawBodyResponse,
                RawBodyRequest = m.RawBodyRequest
            };
        }

        private static ChatMessageLogEntity MapToEntity(ChatMessageLog log)
        {
            return new ChatMessageLogEntity
            {
                Id = log.Id,
                ChatSessionId = log.ChatSessionId,
                MessageId = log.MessageId,
                UserId = log.UserId,
                ProviderId = log.ProviderId,
                ProviderName = log.ProviderName,
                ModelId = log.ModelId,
                ModelName = log.ModelName,
                ModelVersion = log.ModelVersion,
                SystemMessage = log.SystemMessage,
                ChatOptionMarkdown = log.ChatOptionMarkdown,
                ConversationProfileMarkdown = log.ConversationProfileMarkdown,
                UserMessage = log.UserMessage,
                MessageType = log.MessageType.ToString(),
                ParentLogId = log.ParentLogId,
                ChatMessageLogRefId = log.ChatMessageLogRefId,
                IsSuccessful = log.IsSuccessful,
                ResultContent = log.ResultContent,
                ErrorMessage = log.ErrorMessage,
                InputTokens = log.InputTokens,
                OutputTokens = log.OutputTokens,
                TotalTokens = log.TotalTokens,
                ExecutionDurationMs = log.ExecutionDurationMs,
                CreatedAt = log.CreatedAt,
                RawBodyResponse = log.RawBodyResponse,
                RawBodyRequest = log.RawBodyRequest
            };
        }
    }
}

