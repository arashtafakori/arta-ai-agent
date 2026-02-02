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
        public string Profile { get; private set; }
        public string UserId { get; private set; }
        public DateTime UpdatedAt { get; private set; }
        public string Name { get; private set; }
        public bool Enabled { get; private set; }
        public string Description { get; private set; }

        /// <summary>
        /// JSON payload that contains all nested configuration sections:
        /// general, identity, localization, communication, domainPreferences, outputFormatting,
        /// interactionStyle, constraints, summarization, memory, conversationDefaults.
        ///
        /// The JSON is expected to follow the schema enforced by the application layer.
        /// </summary>
        public string PayloadJson { get; private set; }

        public ConversationProfile(
            string id,
            string profile,
            string userId,
            string name,
            bool enabled,
            string payloadJson,
            string? description = null)
            : this(
                id,
                profile,
                userId,
                name,
                enabled,
                payloadJson,
                description,
                DateTime.UtcNow)
        {
        }

        public ConversationProfile(
            string id,
            string profile,
            string userId,
            string name,
            bool enabled,
            string payloadJson,
            string? description,
            DateTime updatedAt)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));

            Profile = string.IsNullOrWhiteSpace(profile) ? string.Empty : profile.Trim();
            UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            Name = NormalizeRequired(name, nameof(Name), DomainConstraints.Length250);
            Enabled = enabled;
            Description = NormalizeOptional(description, nameof(Description), DomainConstraints.Length5000);
            PayloadJson = payloadJson ?? "{}";

            UpdatedAt = updatedAt == default ? DateTime.UtcNow : updatedAt;
        }

        public static ConversationProfile CreateBase(string profile, string userId, string name, bool enabled = true, string? payloadJson = null, string? description = null)
        {
            var id = NanoId.NewNanoId();
            return new ConversationProfile(
                id,
                profile: profile,
                userId: userId,
                name: name,
                enabled: enabled,
                payloadJson: payloadJson ?? "{}",
                description: description);
        }

        public void UpdateBase(string? userId, string? name, bool? enabled, string? description)
        {
            if (userId != null)
            {
                UserId = NormalizeRequired(userId, nameof(UserId), DomainConstraints.Length100);
            }

            if (name != null)
            {
                Name = NormalizeRequired(name, nameof(Name), DomainConstraints.Length250);
            }

            if (enabled != null)
            {
                Enabled = enabled.Value;
            }

            if (description != null)
            {
                Description = NormalizeOptional(description, nameof(Description), DomainConstraints.Length5000);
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

        private static string NormalizeOptional(string? value, string propertyName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new EntityFieldLengthOutOfRangeException(DomainObjectsNames.ConversationProfile, propertyName, 0, maxLength);

            return trimmed;
        }

        private void BumpVersion()
        {
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public enum ConversationProfileChangeType
    {
        Created,
        BaseUpdated,
        PayloadUpdated,
        Deleted,
        Duplicated
    }
}
