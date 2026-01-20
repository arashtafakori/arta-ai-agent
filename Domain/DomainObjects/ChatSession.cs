using System;
using System.Collections.Generic;
using System.Linq;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ChatSession
    {
        public string Id { get; }
        public string Profile { get; }
        public string UserId { get; }
        public string? ChatId { get; private set; }
        public string? Title { get; private set; }
        public string? LastSummary { get; private set; }
        public bool IsPinned { get; private set; }
        public bool IsTemporaryChat { get; private set; }
        public string VersionId { get; private set; }
        public bool IsActionSession { get; private set; }
        public DateTime UpdatedAt { get; private set; }
        public DateTime CreatedAt { get; }
        private readonly List<ChatMessage> _messages = new();
        public IReadOnlyList<ChatMessage> Messages => _messages.AsReadOnly();

        public ChatSession(string id, string profile, string userId, string? chatId, string? title, string? lastSummary, bool isPinned, bool isTemporaryChat, bool isActionSession, string versionId, DateTime updatedAt, DateTime createdAt, IEnumerable<ChatMessage>? messages = null)
        {
            Id = id;
            Profile = string.IsNullOrWhiteSpace(profile) ? string.Empty : profile.Trim();
            UserId = userId;
            ChatId = chatId;
            Title = title;
            LastSummary = lastSummary;
            IsPinned = isPinned;
            IsTemporaryChat = isTemporaryChat;
            IsActionSession = isActionSession;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
            CreatedAt = createdAt == default ? DateTime.UtcNow : createdAt;
            
            if (messages != null)
            {
                _messages.AddRange(messages);
            }
        }

        public static ChatSession Create(string profile, string userId, string? chatId = null, string? title = null, bool isTemporaryChat = false, bool isActionSession = false)
        {
            var id = NanoId.NewNanoId();
            return new ChatSession(
                id: id,
                profile: profile,
                userId: userId,
                chatId: chatId,
                title: title,
                lastSummary: null,
                isPinned: false,
                isTemporaryChat: isTemporaryChat,
                isActionSession: isActionSession,
                versionId: NanoId.NewNanoId(),
                updatedAt: DateTime.UtcNow,
                createdAt: DateTime.UtcNow
            );
        }

        public void UpdateTitle(string? title)
        {
            if (title != null)
            {
                if (title.Length > DomainConstraints.Length250)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ChatSession, nameof(Title), 0, DomainConstraints.Length250);
                Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
            }
            BumpVersion();
        }

        public void UpdateLastSummary(string? lastSummary)
        {
            if (lastSummary != null)
            {
                if (lastSummary.Length > DomainConstraints.Length5000)
                    throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ChatSession, nameof(LastSummary), 0, DomainConstraints.Length5000);
                LastSummary = string.IsNullOrWhiteSpace(lastSummary) ? null : lastSummary.Trim();
            }
            BumpVersion();
        }

        public void TogglePin()
        {
            IsPinned = !IsPinned;
            BumpVersion();
        }

        public void AddMessage(ChatMessage message)
        {
            if (message == null)
                throw new ApplicationValidationException("Message cannot be null");
            
            _messages.Add(message);
            BumpVersion();
        }

        public void AddMessages(IEnumerable<ChatMessage> messages)
        {
            if (messages == null)
                throw new ApplicationValidationException("Messages cannot be null");
            
            _messages.AddRange(messages);
            BumpVersion();
        }

        public void ClearMessages()
        {
            _messages.Clear();
            BumpVersion();
        }

        public void RemoveMessage(string messageId)
        {
            var message = _messages.FirstOrDefault(m => m.Id == messageId);
            if (message != null)
            {
                _messages.Remove(message);
                BumpVersion();
            }
        }

        public void SetChatId(string? chatId)
        {
            ChatId = chatId;
            BumpVersion();
        }

        private void BumpVersion()
        {
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }
    }
}