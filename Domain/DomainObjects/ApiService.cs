using System;
using Artasoft.Utils.Domain;

namespace Domain
{
    public class ApiService
    {
        public string Id { get; }
        public string ActionId { get; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public string BaseUrl { get; private set; }
        public DateTime CreatedAt { get; }
        public DateTime UpdatedAt { get; private set; }

        public ApiService(
            string id,
            string actionId,
            string name,
            string? description,
            string baseUrl,
            DateTime createdAt,
            DateTime updatedAt)
        {
            Id = id;
            ActionId = actionId;
            Name = name;
            Description = description;
            BaseUrl = baseUrl;
            CreatedAt = createdAt;
            UpdatedAt = updatedAt;
        }

        public static ApiService Create(
            string actionId,
            string name,
            string? description,
            string baseUrl)
        {
            var now = DateTime.UtcNow;
            return new ApiService(
                id: NanoId.NewNanoId(),
                actionId: actionId,
                name: name,
                description: description,
                baseUrl: baseUrl,
                createdAt: now,
                updatedAt: now
            );
        }

        public void Update(
            string name,
            string? description,
            string baseUrl)
        {
            Name = name;
            Description = description;
            BaseUrl = baseUrl;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}

