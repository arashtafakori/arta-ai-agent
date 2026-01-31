using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ApiEndpoint
    {
        public string Id { get; }
        public string ApiServiceId { get; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public string Type { get; private set; }
        public string? Definition { get; private set; }
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public ApiEndpoint(
            string id,
            string apiServiceId,
            string name,
            string? description,
            string type,
            string? definition,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            ApiServiceId = apiServiceId;
            Name = name;
            Description = description;
            Type = type;
            Definition = definition;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static ApiEndpoint Create(
            string apiServiceId,
            string name,
            string? description,
            string type,
            string? definition)
        {
            var now = DateTime.UtcNow;
            return new ApiEndpoint(
                id: NanoId.NewNanoId(),
                apiServiceId: apiServiceId,
                name: name,
                description: description,
                type: type,
                definition: definition,
                createdAt: now,
                updatedAt: now
            );
        }

        public void Update(
            string name,
            string? description,
            string type,
            string? definition)
        {
            Name = name;
            Description = description;
            Type = type;
            Definition = definition;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}


