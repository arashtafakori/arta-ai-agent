using System;

namespace Domain
{
    /// <summary>
    /// Represents a detailed audit log for AI interactions, capturing the exact state 
    /// of the prompt and the resulting provider response or error.
    /// </summary>
    public class ChatMessageLog
    {
        // --- 1. General Identifiers ---
        public string Id { get; set; } = default!;          // Unique ID for this log entry (NanoId)
        public string ChatSessionId { get; set; } = default!; // The session this log belongs to
        public string? MessageId { get; set; }               // The ID of the actual ChatMessage record shown to the user
        public string? UserId { get; set; }                  // The user who initiated the request
        public string? ActionActivityId { get; set; }        // The action activity that initiated the request (if any)

        // --- 2. Provider & Model Information ---
        public string ProviderId { get; set; } = default!;   // e.g. "deepseek-provider-01"
        public string ProviderName { get; set; } = default!; // e.g. "Deepseek"
        public string ModelId { get; set; } = default!;      // Internal model reference ID
        public string ModelName { get; set; } = default!;    // Human readable name: "Deepseek Chat"
        public string ModelVersion { get; set; } = default!; // Technical version: "deepseek-chat"

        // --- 3. Prompt Context (Snapshots of System Message) ---
        // These capture the logic provided to the AI at the time of request.
        public string? SystemMessage { get; set; }           // The full system message sent to the AI
        public string? ChatOptionMarkdown { get; set; }      // Part 1: Chat Option preview as markdown (deprecated)
        public string? ConversationProfileMarkdown { get; set; } // Part 2: Conversation Profile preview as markdown (deprecated)
        public string? UserMessage { get; set; }             // The raw prompt sent by the user

        // --- 4. Request / Response Relationship ---
        public LogMessageType MessageType { get; set; }      // Request or Response
        /// <summary>
        /// If this is a Response log, this field points to the Id of the Request log that triggered it.
        /// </summary>
        public string? ParentLogId { get; set; }
        public string? ChatMessageLogRefId { get; set; }      // Reference to the request log ID for response logs

        // --- 5. Outcome & Content ---
        public bool IsSuccessful { get; set; }               // True if the AI returned a valid result
        public string? ResultContent { get; set; }           // The text/result returned by the AI (if successful)
        public string? ErrorMessage { get; set; }            // The detailed exception or error (if failed)

        // --- 6. Usage & Performance ---
        public int? InputTokens { get; set; }                // Prompt tokens consumed
        public int? OutputTokens { get; set; }               // Completion tokens generated
        public int? TotalTokens { get; set; }                // Sum of Input + Output
        public long ExecutionDurationMs { get; set; }        // Total time taken for the provider call

        // --- 7. Metadata ---
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? RawBodyResponse { get; set; }         // Optional: Full JSON dump from provider for deep debugging
        public string? RawBodyRequest { get; set; }          // Optional: Full JSON dump of the request sent to provider
    }

    public enum LogMessageType
    {
        Request,
        Response
    }
}

