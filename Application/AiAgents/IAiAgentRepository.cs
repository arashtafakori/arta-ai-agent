using Domain;
using System.Collections.Generic;

namespace Application
{
    public interface IAiAgentRepository
    {
        IEnumerable<AiAgent> GetAll();
        AiAgent? GetById(string id);
        AiAgent? GetByName(string name);
        void Add(AiAgent aiAgent);
        void Remove(AiAgent aiAgent);
        void UpdateInfo(AiAgent aiAgent);
        void Clear();
    }
}
