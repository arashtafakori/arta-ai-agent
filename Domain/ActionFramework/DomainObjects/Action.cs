using System;
using Artasoft.Utils.Domain;

namespace Artasoft.ActionFramework.Domain
{
    public class Action
    {
        public string Id { get; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public Action(
            string id,
            string name,
            string? description,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            Name = name;
            Description = description;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static Action Create(string name, string? description)
        {
            var now = DateTime.UtcNow;
            return new Action(
                id: NanoId.NewNanoId(),
                name: name,
                description: description,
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

