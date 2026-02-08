using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ActionCategory
    {
        public string Id { get; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public bool BuiltIn { get; private set; }
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public ActionCategory(
            string id,
            string name,
            string? description,
            bool builtIn,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            Name = name;
            Description = description;
            BuiltIn = builtIn;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static ActionCategory Create(string name, string? description, bool builtIn = false)
        {
            var now = DateTime.UtcNow;
            return new ActionCategory(
                id: NanoId.NewNanoId(),
                name: name,
                description: description,
                builtIn: builtIn,
                createdAt: now,
                updatedAt: now
            );
        }

        public void UpdateBase(string name, string? description)
        {
            Name = name;
            Description = description;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

