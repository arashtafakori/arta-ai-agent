using Domain;
using System.Collections.Generic;

namespace Application
{
    public interface IAiProviderRepository
    {
        IEnumerable<AiProvider> GetAll();
        AiProvider? GetById(string id);
        AiProvider? GetByName(string name);
        void Add(AiProvider aiProvider);
        void Remove(AiProvider aiProvider);
        void UpdateInfo(AiProvider aiProvider);
        void Clear();
    }
}
