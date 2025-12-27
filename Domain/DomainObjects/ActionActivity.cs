using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ActionActivity
    {
        public string Id { get; }
        public string ActionId { get; }
        public string ChatSessionId { get; }
        public string? ExecutionPlan { get; private set; } // JSON string
        public string Status { get; private set; } // Running, Paused, Stopped, Completed
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public ActionActivity(string id, string actionId, string chatSessionId, string? executionPlan, string status, DateTime createdAt, DateTime updatedAt)
        {
            Id = id;
            ActionId = actionId;
            ChatSessionId = chatSessionId;
            ExecutionPlan = executionPlan;
            Status = status;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static ActionActivity Create(string actionId, string chatSessionId, string? executionPlan)
        {
            return new ActionActivity(
                id: NanoId.NewNanoId(),
                actionId: actionId,
                chatSessionId: chatSessionId,
                executionPlan: executionPlan,
                status: "Running",
                createdAt: DateTime.UtcNow,
                updatedAt: DateTime.UtcNow
            );
        }

        public void UpdateStatus(string status)
        {
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

