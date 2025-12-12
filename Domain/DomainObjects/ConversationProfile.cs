using System;
using Artasoft.Utils.Application;
using Artasoft.Utils.Domain;

namespace Domain
{
    /// <summary>
    /// Conversation profile configuration used by the AI agent.
    ///
    /// The complex nested configuration (identity, localization, communication, etc.)
    /// is stored as a JSON payload. The application layer is responsible for
    /// shaping that JSON.
    /// </summary>
    public class ConversationProfile
    {
        public string Id { get; }
        public string UserId { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        /// <summary>
        /// JSON payload that contains all nested configuration sections:
        /// basic, identity, localization, communication, domainPreferences, outputFormatting,
        /// interactionStyle, constraints, summarization, memory, conversationDefaults.
        ///
        /// The JSON is expected to follow the schema enforced by the application layer.
        /// </summary>
        public string PayloadJson { get; private set; }

        public ConversationProfile(
            string id,
            string userId,
            string payloadJson)
            : this(
                id,
                userId,
                payloadJson,
                NanoId.NewNanoId(),
                DateTime.UtcNow)
        {
        }

        public ConversationProfile(
            string id,
            string userId,
            string payloadJson,
            string versionId,
            DateTime updatedAt)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));

            UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            PayloadJson = payloadJson ?? "{}";

            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static ConversationProfile CreateBase(string userId, string? payloadJson = null)
        {
            var id = NanoId.NewNanoId();
            return new ConversationProfile(
                id,
                userId: userId,
                payloadJson: payloadJson ?? "{}");
        }

        public void UpdateBase(string? userId)
        {
            if (userId != null)
            {
                UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            }

            BumpVersion();
        }

        public void UpdatePayload(string payloadJson)
        {
            PayloadJson = payloadJson ?? "{}";
            BumpVersion();
        }

        private static string NormalizeRequired(string value, string propertyName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw ApplicationValidationException.RequiredField(propertyName);

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ConversationProfile, propertyName, 1, maxLength);

            return trimmed;
        }

        private void BumpVersion()
        {
            VersionId = NanoId.NewNanoId();
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
