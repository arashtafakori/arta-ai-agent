using System;
using Artasoft.Utils.Domain;

namespace Artasoft.ActionFramework.Domain
{
    public class ActionSetup
    {
        public string Id { get; }
        public string ActionId { get; }
        public bool Protected { get; private set; }
        public string Name { get; private set; }
        public string? ChatOptionId { get; private set; }
        public string? ConversationProfileId { get; private set; }
        public string? ProviderId { get; private set; }
        public string? ModelId { get; private set; }
        public string? ChatOptionSetup { get; private set; }
        public string? ConversationProfileSetup { get; private set; }
        public string? Steps { get; private set; } // JSON string
        public string? Layouts { get; private set; } // JSON string
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public ActionSetup(
            string id,
            string actionId,
            bool protectedValue,
            string name,
            string? chatOptionId,
            string? conversationProfileId,
            string? providerId,
            string? modelId,
            string? chatOptionSetup,
            string? conversationProfileSetup,
            string? steps,
            string? layouts,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            ActionId = actionId;
            Protected = protectedValue;
            Name = name;
            ChatOptionId = chatOptionId;
            ConversationProfileId = conversationProfileId;
            ProviderId = providerId;
            ModelId = modelId;
            ChatOptionSetup = chatOptionSetup;
            ConversationProfileSetup = conversationProfileSetup;
            Steps = steps;
            Layouts = layouts;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static ActionSetup Create(
            string actionId,
            string name,
            bool protectedValue = false,
            string? chatOptionId = null,
            string? conversationProfileId = null,
            string? providerId = null,
            string? modelId = null,
            string? chatOptionSetup = null,
            string? conversationProfileSetup = null,
            string? steps = null,
            string? layouts = null)
        {
            var now = DateTime.UtcNow;
            return new ActionSetup(
                id: NanoId.NewNanoId(),
                actionId: actionId,
                protectedValue: protectedValue,
                name: name,
                chatOptionId: chatOptionId,
                conversationProfileId: conversationProfileId,
                providerId: providerId,
                modelId: modelId,
                chatOptionSetup: chatOptionSetup,
                conversationProfileSetup: conversationProfileSetup,
                steps: steps,
                layouts: layouts,
                createdAt: now,
                updatedAt: now
            );
        }

        public void UpdateBase(
            string name,
            bool? protectedValue = null,
            string? chatOptionId = null,
            string? conversationProfileId = null,
            string? providerId = null,
            string? modelId = null,
            string? chatOptionSetup = null,
            string? conversationProfileSetup = null,
            string? steps = null,
            string? layouts = null)
        {
            Name = name;
            if (protectedValue.HasValue)
            {
                Protected = protectedValue.Value;
            }
            ChatOptionId = chatOptionId;
            ConversationProfileId = conversationProfileId;
            ProviderId = providerId;
            ModelId = modelId;
            ChatOptionSetup = chatOptionSetup;
            ConversationProfileSetup = conversationProfileSetup;
            Steps = steps;
            Layouts = layouts;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

