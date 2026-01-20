using Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Application;
using System.Text.Json;
using Application.ChatMessageLogs;

namespace Application
{
    public class ChatSessionService
    {
        private readonly IChatSessionRepository _chatSessionRepository;
        private readonly IChatMessageRepository _chatMessageRepository;
        private readonly ChatMessageLogService _chatMessageLogService;
        private readonly IChronicleClient _chronicleClient;
        private readonly ICurrentUserService _currentUser;

        public ChatSessionService(
            IChatSessionRepository chatSessionRepository,
            IChatMessageRepository chatMessageRepository,
            ChatMessageLogService chatMessageLogService,
            IChronicleClient chronicleClient,
            ICurrentUserService currentUser)
        {
            _chatSessionRepository = chatSessionRepository;
            _chatMessageRepository = chatMessageRepository;
            _chatMessageLogService = chatMessageLogService;
            _chronicleClient = chronicleClient;
            _currentUser = currentUser;
        }

        public IEnumerable<ChatSession> List()
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId)) return Enumerable.Empty<ChatSession>();

            return _chatSessionRepository.GetByUserId(userId)
                .Where(cs => !cs.IsTemporaryChat)
                .OrderByDescending(cs => cs.IsPinned)
                .ThenByDescending(cs => cs.UpdatedAt);
        }

        public ChatSession GetById(string id, bool throwIfNotFound = false)
        {
            var chatSession = _chatSessionRepository.GetById(id);
            if (throwIfNotFound && chatSession == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);
            
            // Security check: only owner can access
            if (chatSession != null && chatSession.UserId != _currentUser.UserId)
            {
                if (throwIfNotFound) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);
                return null!;
            }

            return chatSession!;
        }

        public ChatSession Create(string? title = null, bool isTemporaryChat = false, bool isActionSession = false, string? chatId = null)
        {
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId)) throw new ApplicationValidationException("User ID is required");

            var chatSession = ChatSession.Create(_currentUser.Profile ?? string.Empty, userId, chatId, title, isTemporaryChat, isActionSession);
            _chatSessionRepository.Add(chatSession);

            var json = SerializeSnapshot(chatSession);
            var enhanced = AddAction(json, "Chat session created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
            return chatSession;
        }

        public void UpdateTitle(string id, string? title)
        {
            var chatSession = GetById(id, throwIfNotFound: true);

            var prevTitle = chatSession.Title;
            chatSession.UpdateTitle(title);
            _chatSessionRepository.UpdateInfo(chatSession);

            var changeType = DetermineTitleChangeType(prevTitle, chatSession.Title);
            var json = SerializeSnapshot(chatSession);
            var actionMessage = MapActionToMessage(changeType, prevTitle, chatSession.Title);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
        }

        public void UpdateLastSummary(string id, string? lastSummary)
        {
            var chatSession = GetById(id, throwIfNotFound: true);

            chatSession.UpdateLastSummary(lastSummary);
            _chatSessionRepository.UpdateInfo(chatSession);

            var json = SerializeSnapshot(chatSession);
            var enhanced = AddAction(json, "Chat session summary updated");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
        }

        public void TogglePin(string id)
        {
            var chatSession = GetById(id, throwIfNotFound: true);

            var wasPinned = chatSession.IsPinned;
            chatSession.TogglePin();
            _chatSessionRepository.UpdateInfo(chatSession);

            var actionMessage = wasPinned ? "Chat session unpinned" : "Chat session pinned";
            var json = SerializeSnapshot(chatSession);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
        }

        public void UpdateMessageLogId(string chatSessionId, string messageId, string logId)
        {
            var message = _chatMessageRepository.GetById(messageId);
            if (message != null && message.ChatSessionId == chatSessionId)
            {
                message.UpdateLogId(logId);
                _chatMessageRepository.UpdateInfo(message);
                
                // We also need to update it in the ChatSession object if we loaded it, but here we work with repositories.
                // However, since ChatSession contains a list of messages, if we don't update the session's message list, it might get out of sync 
                // if the repository implementation treats them separately (like Mongo does).
                // In Mongo implementation, ChatSessionRepository.GetById loads messages from ChatMessage collection.
                // So updating ChatMessage repository should be enough for next load.
                
                // But wait, the InMemory implementation might duplicate data or share references?
                // InMemory implementation:
                // ChatSessionRepository constructs ChatSession with NEW ChatMessage objects from DB.
                // So updating the DB message entity is correct.
            }
        }

        public ChatMessage AddMessage(string chatSessionId, MessageSender sender, string content, bool isError = false, string? errorDetails = null, string? logId = null)
        {
            var chatSession = GetById(chatSessionId, throwIfNotFound: true);
            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId)) throw new ApplicationValidationException("User ID is required");

            var message = ChatMessage.Create(userId, chatSessionId, sender, content, isError, errorDetails, logId);
            _chatMessageRepository.Add(message);
            chatSession.AddMessage(message);
            _chatSessionRepository.UpdateInfo(chatSession);

            // If logId is provided, update the log entry to point to this message
            if (!string.IsNullOrEmpty(logId))
            {
                try
                {
                    var log = _chatMessageLogService.GetById(logId);
                    if (log != null)
                    {
                        log.MessageId = message.Id;
                        _chatMessageLogService.Update(log);
                    }
                }
                catch { }
            }

            var messageJson = SerializeMessageSnapshot(message);
            var messageEnhanced = AddAction(messageJson, "Message added");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatMessage, message.Id, messageEnhanced);

            var sessionJson = SerializeSnapshot(chatSession);
            var sessionEnhanced = AddAction(sessionJson, "Message added to chat session");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, sessionEnhanced);

            return message;
        }

        public void Delete(string id)
        {
            var chatSession = _chatSessionRepository.GetById(id);
            if (chatSession == null) return;
            
            // Security check: only owner can delete
            if (chatSession.UserId != _currentUser.UserId) return;

            // Delete all messages first
            _chatMessageRepository.RemoveByChatSessionId(id);

            // Delete all message logs
            _chatMessageLogService.RemoveByChatSessionId(id);
            
            // Then delete the session
            _chatSessionRepository.Remove(chatSession);

            var json = SerializeSnapshot(chatSession, deleted: true);
            var enhanced = AddAction(json, "Chat session deleted");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
        }

        public void DeleteTemporarySessionsOlderThan24Hours()
        {
            var allSessions = _chatSessionRepository.GetAll();
            var cutoff = DateTime.UtcNow.AddHours(-24);
            var toDelete = allSessions.Where(cs => cs.IsTemporaryChat && cs.UpdatedAt < cutoff).ToList();

            foreach (var cs in toDelete)
            {
                _chatMessageRepository.RemoveByChatSessionId(cs.Id);
                _chatMessageLogService.RemoveByChatSessionId(cs.Id);
                _chatSessionRepository.Remove(cs);
            }
        }

        private static string SerializeSnapshot(ChatSession cs, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = cs.Id,
                ["title"] = cs.Title,
                ["lastSummary"] = cs.LastSummary,
                ["isPinned"] = cs.IsPinned,
                ["versionId"] = cs.VersionId,
                ["updatedAt"] = cs.UpdatedAt,
                ["createdAt"] = cs.CreatedAt,
                ["messageCount"] = cs.Messages.Count
            };
            if (deleted) payload["deleted"] = true;
            return JsonSerializer.Serialize(payload);
        }

        private static string SerializeMessageSnapshot(ChatMessage message, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = message.Id,
                ["chatSessionId"] = message.ChatSessionId,
                ["sender"] = message.Sender.ToString(),
                ["content"] = message.Content,
                ["sentAt"] = message.SentAt,
                ["isError"] = message.IsError,
                ["errorDetails"] = message.ErrorDetails,
                ["logId"] = message.LogId,
                ["versionId"] = message.VersionId,
                ["updatedAt"] = message.UpdatedAt
            };
            if (deleted) payload["deleted"] = true;
            return JsonSerializer.Serialize(payload);
        }

        private static string AddAction(string snapshotJson, string actionMessage)
        {
            try
            {
                var snapshot = JsonSerializer.Deserialize<Dictionary<string, object?>>(snapshotJson);
                if (snapshot != null)
                {
                    snapshot["action"] = actionMessage;
                    return JsonSerializer.Serialize(snapshot);
                }
            }
            catch { }
            return snapshotJson;
        }

        private enum ChatSessionChangeType
        {
            Updated,
            TitleUpdated,
            Pinned,
            Unpinned,
            SummaryUpdated
        }

        private static ChatSessionChangeType DetermineTitleChangeType(string? prevTitle, string? currTitle)
        {
            if (!string.Equals(prevTitle ?? string.Empty, currTitle ?? string.Empty, StringComparison.Ordinal))
            {
                return ChatSessionChangeType.TitleUpdated;
            }
            return ChatSessionChangeType.Updated;
        }

        private string MapActionToMessage(ChatSessionChangeType changeType, string? prevTitle, string? currTitle)
        {
            return changeType switch
            {
                ChatSessionChangeType.TitleUpdated => $"Chat session title updated from \"{prevTitle ?? "(empty)"}\" to \"{currTitle ?? "(empty)"}\"",
                ChatSessionChangeType.Pinned => "Chat session pinned",
                ChatSessionChangeType.Unpinned => "Chat session unpinned",
                ChatSessionChangeType.SummaryUpdated => "Chat session summary updated",
                _ => "Chat session updated"
            };
        }
    }
}