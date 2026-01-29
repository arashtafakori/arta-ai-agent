using System;
using Artasoft.Utils.Domain;

namespace Artasoft.ActionFramework.Domain
{
    public class ActionActivityLog
    {
        public string Id { get; }
        public string ActionActivityId { get; }
        public string? Log { get; private set; } // JSON string
        public DateTime CreatedAt { get; }

        public ActionActivityLog(string id, string actionActivityId, string? log, DateTime createdAt)
        {
            Id = id;
            ActionActivityId = actionActivityId;
            Log = log;
            CreatedAt = createdAt;
        }

        public static ActionActivityLog Create(string actionActivityId, string? log)
        {
            return new ActionActivityLog(
                id: NanoId.NewNanoId(),
                actionActivityId: actionActivityId,
                log: log,
                createdAt: DateTime.UtcNow
            );
        }
    }
}

