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
    /// shaping that JSON and for mapping tag identifiers to tag names.
    /// </summary>
    public class ConversationProfile
    {
        public string Id { get; }
        public string Title { get; private set; }
        public int ProfileVersion { get; private set; }
        public bool IsEnabled { get; private set; }
        public string UserId { get; private set; }
        public string VersionId { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        /// <summary>
        /// JSON payload that contains all nested configuration sections:
        /// identity, localization, communication, domainPreferences, outputFormatting,
        /// interactionStyle, constraints, summarization, memory, conversationDefaults.
        ///
        /// The JSON is expected to follow the schema enforced by the application layer.
        /// </summary>
        public string PayloadJson { get; private set; }

        public ConversationProfile(
            string id,
            string title,
            int profileVersion,
            bool isEnabled,
            string userId,
            string payloadJson)
            : this(
                id,
                title,
                profileVersion,
                isEnabled,
                userId,
                payloadJson,
                NanoId.NewNanoId(),
                DateTime.UtcNow)
        {
        }

        public ConversationProfile(
            string id,
            string title,
            int profileVersion,
            bool isEnabled,
            string userId,
            string payloadJson,
            string versionId,
            DateTime updatedAt)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));

            Title = NormalizeRequired(title, nameof(Title), DomainConstraints.Length100);
            if (profileVersion <= 0)
                throw new ApplicationValidationException("ProfileVersion must be greater than zero.");
            ProfileVersion = profileVersion;

            IsEnabled = isEnabled;

            UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            PayloadJson = payloadJson ?? "{}";

            VersionId = string.IsNullOrWhiteSpace(versionId) ? NanoId.NewNanoId() : versionId;
            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static ConversationProfile CreateBase(string title, string userId, int profileVersion = 1, string? payloadJson = null)
        {
            var id = NanoId.NewNanoId();
            return new ConversationProfile(
                id,
                title,
                profileVersion <= 0 ? 1 : profileVersion,
                isEnabled: true,
                userId: userId,
                payloadJson: payloadJson ?? "{}");
        }

        public void UpdateBase(string? title, bool? isEnabled, int? profileVersion, string? userId)
        {
            if (title != null)
            {
                Title = NormalizeRequired(title, nameof(Title), DomainConstraints.Length100);
            }

            if (isEnabled.HasValue)
            {
                IsEnabled = isEnabled.Value;
            }

            if (profileVersion.HasValue)
            {
                if (profileVersion.Value <= 0)
                    throw new ApplicationValidationException("ProfileVersion must be greater than zero.");
                ProfileVersion = profileVersion.Value;
            }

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


