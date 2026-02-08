using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ActionActivity
    {
        public string Id { get; }
        public string ActionCategoryId { get; }
        public int TargetCycleCount { get; private set; }
        public bool IsClosed { get; private set; }
        public string? Setup { get; private set; } // JSON string
        public string? CachedPreferences { get; private set; } // JSON string
        public string Status { get; private set; } // Running, Paused, Stopped, Completed, Outdated
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public ActionActivity(
            string id,
            string actionCategoryId,
            int targetCycleCount,
            bool isClosed,
            string? setup,
            string? cachedPreferences,
            string status,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            ActionCategoryId = actionCategoryId;
            TargetCycleCount = targetCycleCount;
            IsClosed = isClosed;
            Setup = setup;
            CachedPreferences = cachedPreferences;
            Status = status;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static ActionActivity Create(
            string actionCategoryId,
            int targetCycleCount = 0,
            string? setup = null,
            string? cachedPreferences = null)
        {
            return new ActionActivity(
                id: NanoId.NewNanoId(),
                actionCategoryId: actionCategoryId,
                targetCycleCount: targetCycleCount,
                isClosed: false,
                setup: setup,
                cachedPreferences: cachedPreferences,
                status: "Stopped",
                createdAt: DateTime.UtcNow,
                updatedAt: DateTime.UtcNow
            );
        }

        public void UpdateStatus(string status)
        {
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Close()
        {
            IsClosed = true;
            Status = "Stopped";
            UpdatedAt = DateTime.UtcNow;
        }

        public void Outdate()
        {
            IsClosed = true;
            Status = "Outdated";
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateSetup(string? setup, string? cachedPreferences = null)
        {
            if (IsClosed) return;
            Setup = setup;
            CachedPreferences = cachedPreferences ?? CachedPreferences;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateCachedPreferences(string cachedPreferences)
        {
            CachedPreferences = cachedPreferences;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

