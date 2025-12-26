using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ChatMessage
    {
        public string Id { get; }
        public string Profile { get; }
        public string UserId { get; }
        public string ChatSessionId { get; }
        public MessageSender Sender { get; }
        public string Content { get; private set; }
        public DateTime SentAt { get; }
        public bool IsError { get; private set; }
        public string? ErrorDetails { get; private set; }
        public string? LogId { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public ChatMessage(string id, string profile, string userId, string chatSessionId, MessageSender sender, string content, DateTime sentAt, bool isError, string? errorDetails, string? logId, string versionId, DateTime updatedAt)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw ApplicationValidationException.RequiredField(nameof(UserId));
            if (string.IsNullOrWhiteSpace(chatSessionId))
                throw ApplicationValidationException.RequiredField(nameof(ChatSessionId));
            if (string.IsNullOrWhiteSpace(content))
                throw ApplicationValidationException.RequiredField(nameof(Content));
            if (content.Length > DomainConstraints.Length5000)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ChatMessage, nameof(Content), 0, DomainConstraints.Length5000);

            Id = id;
            Profile = string.IsNullOrWhiteSpace(profile) ? string.Empty : profile.Trim();
            UserId = userId;
            ChatSessionId = chatSessionId;
            Sender = sender;
            Content = content.Trim();
            SentAt = sentAt == default ? DateTime.UtcNow : sentAt;
            IsError = isError;
            ErrorDetails = errorDetails;
            LogId = logId;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static ChatMessage Create(string profile, string userId, string chatSessionId, MessageSender sender, string content, bool isError = false, string? errorDetails = null, string? logId = null)
        {
            var id = NanoId.NewNanoId();
            return new ChatMessage(
                id: id,
                profile: profile,
                userId: userId,
                chatSessionId: chatSessionId,
                sender: sender,
                content: content,
                sentAt: DateTime.UtcNow,
                isError: isError,
                errorDetails: errorDetails,
                logId: logId,
                versionId: NanoId.NewNanoId(),
                updatedAt: DateTime.UtcNow
            );
        }

        public void UpdateContent(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                throw ApplicationValidationException.RequiredField(nameof(Content));
            if (content.Length > DomainConstraints.Length5000)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ChatMessage, nameof(Content), 0, DomainConstraints.Length5000);

            Content = content.Trim();
            BumpVersion();
        }

        public void MarkAsError(string? errorDetails = null)
        {
            IsError = true;
            ErrorDetails = errorDetails;
            BumpVersion();
        }

        public void ClearError()
        {
            IsError = false;
            ErrorDetails = null;
            BumpVersion();
        }

        public void UpdateLogId(string logId)
        {
            LogId = logId;
            BumpVersion();
        }

        private void BumpVersion()
        {
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public enum MessageSender
    {
        User,
        AI
    }
}