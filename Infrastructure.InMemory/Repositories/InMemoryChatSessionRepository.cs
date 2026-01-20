using Domain;
using System.Collections.Generic;
using System.Linq;
using Application;
using Infrastructure.InMemory.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory
{
    public class InMemoryChatSessionRepository : AiAgentInMemoryRepositoryBase, IChatSessionRepository
    {
        private readonly ICurrentUserService _currentUserService;

        public InMemoryChatSessionRepository(string databaseName, ICurrentUserService currentUserService) : base(databaseName)
        {
            _currentUserService = currentUserService;
        }

        public IEnumerable<ChatSession> GetAll(bool includeActionSessions = false)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            var query = _db.ChatSessions.AsNoTracking()
                .Where(cs => cs.Profile == profile);

            if (!includeActionSessions)
            {
                query = query.Where(cs => !cs.IsActionSession);
            }

            return query
                .OrderByDescending(cs => cs.IsPinned)
                .ThenByDescending(cs => cs.UpdatedAt)
                .Select(cs => new ChatSession(
                    cs.Id,
                    cs.Profile,
                    cs.UserId,
                    cs.ChatId,
                    cs.Title,
                    cs.LastSummary,
                    cs.IsPinned,
                    cs.IsTemporaryChat,
                    cs.IsActionSession,
                    cs.VersionId,
                    cs.UpdatedAt,
                    cs.CreatedAt,
                    _db.ChatMessages
                        .Where(m => m.ChatSessionId == cs.Id)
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
                        .ToList()
                ))
                .ToList();
        }

        public IEnumerable<ChatSession> GetByUserId(string userId, bool includeActionSessions = false)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            var query = _db.ChatSessions.AsNoTracking()
                .Where(cs => cs.UserId == userId && cs.Profile == profile);

            if (!includeActionSessions)
            {
                query = query.Where(cs => !cs.IsActionSession);
            }

            return query
                .OrderByDescending(cs => cs.IsPinned)
                .ThenByDescending(cs => cs.UpdatedAt)
                .Select(cs => new ChatSession(
                    cs.Id,
                    cs.Profile,
                    cs.UserId,
                    cs.ChatId,
                    cs.Title,
                    cs.LastSummary,
                    cs.IsPinned,
                    cs.IsTemporaryChat,
                    cs.IsActionSession,
                    cs.VersionId,
                    cs.UpdatedAt,
                    cs.CreatedAt,
                    _db.ChatMessages
                        .Where(m => m.ChatSessionId == cs.Id)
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
                        .ToList()
                ))
                .ToList();
        }

        public ChatSession? GetById(string id)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            var cs = _db.ChatSessions.AsNoTracking().FirstOrDefault(x => x.Id == id && x.Profile == profile);
            if (cs == null) return null;

            var messages = _db.ChatMessages
                .Where(m => m.ChatSessionId == id)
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

            return new ChatSession(
                cs.Id,
                cs.Profile,
                cs.UserId,
                cs.ChatId,
                cs.Title,
                cs.LastSummary,
                cs.IsPinned,
                cs.IsTemporaryChat,
                cs.IsActionSession,
                cs.VersionId,
                cs.UpdatedAt,
                cs.CreatedAt,
                messages
            );
        }

        public void Add(ChatSession chatSession)
        {
            _db.Database.EnsureCreated();
            _db.ChatSessions.Add(new ChatSessionEntity
            {
                Id = chatSession.Id,
                Profile = chatSession.Profile,
                UserId = chatSession.UserId,
                ChatId = chatSession.ChatId,
                Title = chatSession.Title,
                LastSummary = chatSession.LastSummary,
                IsPinned = chatSession.IsPinned,
                IsTemporaryChat = chatSession.IsTemporaryChat,
                IsActionSession = chatSession.IsActionSession,
                VersionId = chatSession.VersionId,
                UpdatedAt = chatSession.UpdatedAt,
                CreatedAt = chatSession.CreatedAt
            });

            // Add messages if any
            foreach (var message in chatSession.Messages)
            {
                _db.ChatMessages.Add(new ChatMessageEntity
                {
                    Id = message.Id,
                    UserId = message.UserId,
                    ChatSessionId = message.ChatSessionId,
                    Sender = message.Sender.ToString(),
                    Content = message.Content,
                    SentAt = message.SentAt,
                    IsError = message.IsError,
                    ErrorDetails = message.ErrorDetails,
                    LogId = message.LogId,
                    VersionId = message.VersionId,
                    UpdatedAt = message.UpdatedAt
                });
            }

            _db.SaveChanges();
        }

        public void Remove(ChatSession chatSession)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            
            // Remove logs first
            var logs = _db.ChatMessageLogs.Where(l => l.ChatSessionId == chatSession.Id).ToList();
            if (logs.Any()) _db.ChatMessageLogs.RemoveRange(logs);

            // Remove messages first (EF should handle this if cascade is on, but let's be explicit)
            var messages = _db.ChatMessages.Where(m => m.ChatSessionId == chatSession.Id).ToList();
            if (messages.Any()) _db.ChatMessages.RemoveRange(messages);

            var entity = _db.ChatSessions.Local.FirstOrDefault(e => e.Id == chatSession.Id && e.Profile == profile) ?? new ChatSessionEntity { Id = chatSession.Id, Profile = profile };
            if (_db.Entry(entity).State == EntityState.Detached)
            {
                _db.Attach(entity);
            }
            _db.ChatSessions.Remove(entity);
            _db.SaveChanges();
        }

        public void UpdateInfo(ChatSession chatSession)
        {
            _db.Database.EnsureCreated();
            var profile = _currentUserService.Profile ?? string.Empty;
            var entity = _db.ChatSessions.FirstOrDefault(e => e.Id == chatSession.Id && e.Profile == profile);
            if (entity == null) return;
            entity.Title = chatSession.Title;
            entity.LastSummary = chatSession.LastSummary;
            entity.IsPinned = chatSession.IsPinned;
            entity.VersionId = chatSession.VersionId;
            entity.UpdatedAt = chatSession.UpdatedAt;
            _db.SaveChanges();
        }

        public void Clear()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var sessions = _db.ChatSessions.Where(cs => cs.Profile == profile);
            _db.ChatSessions.RemoveRange(sessions);
            _db.ChatMessages.RemoveRange(_db.ChatMessages);
            _db.ChatMessageLogs.RemoveRange(_db.ChatMessageLogs);
            _db.SaveChanges();
        }
    }
}