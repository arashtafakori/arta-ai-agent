using System.Collections.Generic;
using Domain;

namespace Application
{
    public interface IChatOptionRepository
    {
        ChatOption? GetById(string id);
        IEnumerable<ChatOption> GetAll();
        void Add(ChatOption chatOption);
        void Update(ChatOption chatOption);
        void Remove(ChatOption chatOption);
    }
}

