using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class Chat
    {
        public string Id { get; }
        public string UserId { get; }
        public string? ChatOptionId { get; private set; }
        public string? ConversationProfileId { get; private set; }
        public string? ChatMode { get; private set; } // 'general' or 'specific'
        public string? ProviderId { get; private set; }
        public string? ModelId { get; private set; }
        public string? CachedPreferences { get; private set; } // JSON string
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }
        public DateTime CreatedAt { get; }

        public Chat(
            string id,
            string userId,
            string? chatOptionId,
            string? conversationProfileId,
            string? chatMode,
            string? providerId,
            string? modelId,
            string? cachedPreferences,
            string versionId,
            DateTime updatedAt,
            DateTime createdAt)
        {
            Id = id;
            UserId = userId;
            ChatOptionId = chatOptionId;
            ConversationProfileId = conversationProfileId;
            ChatMode = chatMode;
            ProviderId = providerId;
            ModelId = modelId;
            CachedPreferences = cachedPreferences;
            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
            CreatedAt = createdAt == default ? DateTime.UtcNow : createdAt;
        }

        public static Chat Create(
            string userId,
            string? chatOptionId = null,
            string? conversationProfileId = null,
            string? chatMode = null,
            string? providerId = null,
            string? modelId = null,
            string? cachedPreferences = null)
        {
            return new Chat(
                id: NanoId.NewNanoId(),
                userId: userId,
                chatOptionId: chatOptionId,
                conversationProfileId: conversationProfileId,
                chatMode: chatMode,
                providerId: providerId,
                modelId: modelId,
                cachedPreferences: cachedPreferences,
                versionId: NanoId.NewNanoId(),
                updatedAt: DateTime.UtcNow,
                createdAt: DateTime.UtcNow
            );
        }

        public void Update(
            string? chatOptionId,
            string? conversationProfileId,
            string? providerId,
            string? modelId,
            string? cachedPreferences = null)
        {
            ChatOptionId = chatOptionId;
            ConversationProfileId = conversationProfileId;
            ProviderId = providerId;
            ModelId = modelId;
            if (cachedPreferences != null)
            {
                CachedPreferences = cachedPreferences;
            }
            BumpVersion();
        }

        public void UpdateCachedPreferences(string cachedPreferences)
        {
            CachedPreferences = cachedPreferences;
            BumpVersion();
        }

        private void BumpVersion()
        {
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

