using System.Collections.Generic;
using System.Linq;
using Application;
using Domain;
using Infrastructure.InMemory.Data;

namespace Infrastructure.InMemory
{
    public class InMemoryChatOptionRepository : AiAgentInMemoryRepositoryBase, IChatOptionRepository
    {
        public InMemoryChatOptionRepository(string databaseName) : base(databaseName)
        {
        }

        public ChatOption? GetById(string id)
        {
            var entity = _db.ChatOptions.FirstOrDefault(x => x.Id == id);
            return entity == null ? null : MapToDomain(entity);
        }

        public IEnumerable<ChatOption> GetAll()
        {
            return _db.ChatOptions.Select(MapToDomain).ToList();
        }

        public void Add(ChatOption chatOption)
        {
            var entity = MapToEntity(chatOption);
            _db.ChatOptions.Add(entity);
            _db.SaveChanges();
        }

        public void Update(ChatOption chatOption)
        {
            var entity = _db.ChatOptions.FirstOrDefault(x => x.Id == chatOption.Id);
            if (entity != null)
            {
                entity.Name = chatOption.Name;
                entity.Enabled = chatOption.Enabled;
                entity.Protected = chatOption.Protected;
                entity.Description = chatOption.Description;
                entity.PayloadJson = chatOption.PayloadJson;
                entity.UpdatedAt = chatOption.UpdatedAt;
                _db.SaveChanges();
            }
        }

        public void Remove(ChatOption chatOption)
        {
            var entity = _db.ChatOptions.FirstOrDefault(x => x.Id == chatOption.Id);
            if (entity != null)
            {
                _db.ChatOptions.Remove(entity);
                _db.SaveChanges();
            }
        }

        private static ChatOption MapToDomain(ChatOptionEntity entity)
        {
            return new ChatOption(
                entity.Id,
                entity.UserId,
                entity.Name,
                entity.Enabled,
                entity.Protected,
                entity.PayloadJson,
                entity.Description,
                entity.UpdatedAt);
        }

        private static ChatOptionEntity MapToEntity(ChatOption domain)
        {
            return new ChatOptionEntity
            {
                Id = domain.Id,
                UserId = domain.UserId,
                Name = domain.Name,
                Enabled = domain.Enabled,
                Protected = domain.Protected,
                Description = domain.Description,
                PayloadJson = domain.PayloadJson,
                UpdatedAt = domain.UpdatedAt
            };
        }
    }
}

