using Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Application;
using System.Text.Json;

namespace Application
{
    public class ChatSessionService
    {
        private readonly IChatSessionRepository _chatSessionRepository;
        private readonly IChatMessageRepository _chatMessageRepository;
        private readonly IChronicleClient _chronicleClient;
        private readonly ICurrentUserService _currentUser;

        public ChatSessionService(
            IChatSessionRepository chatSessionRepository,
            IChatMessageRepository chatMessageRepository,
            IChronicleClient chronicleClient,
            ICurrentUserService currentUser)
        {
            _chatSessionRepository = chatSessionRepository;
            _chatMessageRepository = chatMessageRepository;
            _chronicleClient = chronicleClient;
            _currentUser = currentUser;
        }

        public IEnumerable<ChatSession> List()
        {
            return _chatSessionRepository.GetAll()
                .OrderByDescending(cs => cs.IsPinned)
                .ThenByDescending(cs => cs.UpdatedAt);
        }

        public ChatSession GetById(string id, bool throwIfNotFound = false)
        {
            var chatSession = _chatSessionRepository.GetById(id);
            if (throwIfNotFound && chatSession == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);
            return chatSession!;
        }

        public ChatSession Create(string? title = null)
        {
            var chatSession = ChatSession.Create(title);
            _chatSessionRepository.Add(chatSession);

            var json = SerializeSnapshot(chatSession);
            var enhanced = AddAction(json, "Chat session created");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
            return chatSession;
        }

        public void UpdateTitle(string id, string? title)
        {
            var chatSession = _chatSessionRepository.GetById(id);
            if (chatSession == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);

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
            var chatSession = _chatSessionRepository.GetById(id);
            if (chatSession == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);

            chatSession.UpdateLastSummary(lastSummary);
            _chatSessionRepository.UpdateInfo(chatSession);

            var json = SerializeSnapshot(chatSession);
            var enhanced = AddAction(json, "Chat session summary updated");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
        }

        public void TogglePin(string id)
        {
            var chatSession = _chatSessionRepository.GetById(id);
            if (chatSession == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);

            var wasPinned = chatSession.IsPinned;
            chatSession.TogglePin();
            _chatSessionRepository.UpdateInfo(chatSession);

            var actionMessage = wasPinned ? "Chat session unpinned" : "Chat session pinned";
            var json = SerializeSnapshot(chatSession);
            var enhanced = AddAction(json, actionMessage);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
        }

        public ChatMessage AddMessage(string chatSessionId, MessageSender sender, string content, bool isError = false, string? errorDetails = null)
        {
            var chatSession = _chatSessionRepository.GetById(chatSessionId);
            if (chatSession == null) throw new EntityNotFoundApplicationException(DomainObjectsNames.ChatSession);

            var message = ChatMessage.Create(chatSessionId, sender, content, isError, errorDetails);
            _chatMessageRepository.Add(message);
            chatSession.AddMessage(message);
            _chatSessionRepository.UpdateInfo(chatSession);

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

            // Delete all messages first
            _chatMessageRepository.RemoveByChatSessionId(id);
            
            // Then delete the session
            _chatSessionRepository.Remove(chatSession);

            var json = SerializeSnapshot(chatSession, deleted: true);
            var enhanced = AddAction(json, "Chat session deleted");
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ChatSession, chatSession.Id, enhanced);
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