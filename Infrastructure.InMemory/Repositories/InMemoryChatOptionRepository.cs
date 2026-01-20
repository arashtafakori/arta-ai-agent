using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application;
using Domain;
using Infrastructure.InMemory.Data;

namespace Infrastructure.InMemory
{
    public class InMemoryChatOptionRepository : AiAgentInMemoryRepositoryBase, IChatOptionRepository
    {
        private readonly ICurrentUserService _currentUserService;

        public InMemoryChatOptionRepository(string databaseName, ICurrentUserService currentUserService) : base(databaseName)
        {
            _currentUserService = currentUserService;
        }

        public ChatOption? GetById(string id)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var entity = _db.ChatOptions.FirstOrDefault(x => x.Id == id && x.Profile == profile);
            return entity == null ? null : MapToDomain(entity);
        }

        public Task<ChatOption?> GetByIdAsync(string id)
        {
            return Task.FromResult(GetById(id));
        }

        public IEnumerable<ChatOption> GetAll()
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            return _db.ChatOptions.Where(x => x.Profile == profile).Select(MapToDomain).ToList();
        }

        public void Add(ChatOption chatOption)
        {
            var entity = MapToEntity(chatOption);
            _db.ChatOptions.Add(entity);
            _db.SaveChanges();
        }

        public void Update(ChatOption chatOption)
        {
            var profile = _currentUserService.Profile ?? string.Empty;
            var entity = _db.ChatOptions.FirstOrDefault(x => x.Id == chatOption.Id && x.Profile == profile);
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
            var profile = _currentUserService.Profile ?? string.Empty;
            var entity = _db.ChatOptions.FirstOrDefault(x => x.Id == chatOption.Id && x.Profile == profile);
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
                entity.Profile,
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
                Profile = domain.Profile,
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


