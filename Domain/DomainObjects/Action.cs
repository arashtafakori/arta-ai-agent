using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class Action
    {
        public string Id { get; }
        public string ActionCategoryId { get; }
        public bool BuiltIn { get; private set; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public string? Objects { get; private set; } // JSON string
        public string? Layouts { get; private set; } // JSON string
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public Action(
            string id,
            string actionCategoryId,
            bool builtInValue,
            string name,
            string? objects,
            string? layouts,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            ActionCategoryId = actionCategoryId;
            BuiltIn = builtInValue;
            Name = name;
            Objects = objects;
            Layouts = layouts;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static Action Create(
            string actionCategoryId,
            string name,
            bool builtInValue = false,
            string? objects = null,
            string? layouts = null)
        {
            var now = DateTime.UtcNow;
            return new Action(
                id: NanoId.NewNanoId(),
                actionCategoryId: actionCategoryId,
                builtInValue: builtInValue,
                name: name,
                objects: objects,
                layouts: layouts,
                createdAt: now,
                updatedAt: now
            );
        }

        public void UpdateBase(
            string name,
            bool? builtInValue = null,
            string? objects = null,
            string? layouts = null)
        {
            Name = name;
            if (builtInValue.HasValue)
            {
                BuiltIn = builtInValue.Value;
            }
            Objects = objects;
            Layouts = layouts;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

