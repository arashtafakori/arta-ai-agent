using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ActionActivityLog
    {
        public string Id { get; }
        public string ActionActivityId { get; }
        public int CycleIndex { get; }
        public string? ChatMessageId { get; }
        public string? Log { get; private set; } // JSON string
        public DateTime CreatedAt { get; }

        public ActionActivityLog(string id, string actionActivityId, int cycleIndex, string? chatMessageId, string? log, DateTime createdAt)
        {
            Id = id;
            ActionActivityId = actionActivityId;
            CycleIndex = cycleIndex;
            ChatMessageId = chatMessageId;
            Log = log;
            CreatedAt = createdAt;
        }

        public static ActionActivityLog Create(string actionActivityId, int cycleIndex, string? chatMessageId, string? log)
        {
            return new ActionActivityLog(
                id: NanoId.NewNanoId(),
                actionActivityId: actionActivityId,
                cycleIndex: cycleIndex,
                chatMessageId: chatMessageId,
                log: log,
                createdAt: DateTime.UtcNow
            );
        }
    }
}

