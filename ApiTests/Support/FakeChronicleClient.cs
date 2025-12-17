using System.Collections.Generic;
using System.Threading.Tasks;
using Application;

namespace ApiTests.Support
{
    public class FakeChronicleClient : IChronicleClient
    {
        private readonly Dictionary<(string domain, string entity), List<ChronicleDto>> _drafts = new();
        private readonly Dictionary<(string domain, string entity), List<ChronicleDto>> _versions = new();
        private Dictionary<string, object> _deleteDraftResult = new();
        private Dictionary<string, object> _deleteDraftsResult = new();

        public Task DraftAsync(string domainName, string entityId, string dataJson) => Task.CompletedTask;

        public Task<List<ChronicleDto>> ListDraftsAsync(string domainName, string entityId)
        {
            _drafts.TryGetValue((domainName, entityId), out var list);
            return Task.FromResult(list ?? new List<ChronicleDto>());
        }

        public Task<List<ChronicleDto>> ListVersionsAsync(string domainName, string entityId)
        {
            _versions.TryGetValue((domainName, entityId), out var list);
            return Task.FromResult(list ?? new List<ChronicleDto>());
        }

        public void SetDrafts(string domain, string entity, List<ChronicleDto> items)
        {
            _drafts[(domain, entity)] = items;
        }

        public void SetVersions(string domain, string entity, List<ChronicleDto> items)
        {
            _versions[(domain, entity)] = items;
        }

        public Task<Dictionary<string, object>> DeleteDraftAsync(string draftId) => Task.FromResult(_deleteDraftResult);
        public Task<Dictionary<string, object>> DeleteDraftsAsync(string domainName, string entityId) => Task.FromResult(_deleteDraftsResult);

        public void SetDeleteDraftResult(Dictionary<string, object> obj) { _deleteDraftResult = obj; }
        public void SetDeleteDraftsResult(Dictionary<string, object> obj) { _deleteDraftsResult = obj; }
    }
}


