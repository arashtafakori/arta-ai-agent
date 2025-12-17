using Application;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.ChronicleClientService
{
	public class NoOpChronicleClient : IChronicleClient
	{
		public Task DraftAsync(string domainName, string entityId, string dataJson) => Task.CompletedTask;

		public Task<List<ChronicleDto>> ListDraftsAsync(string domainName, string entityId) => Task.FromResult(new List<ChronicleDto>());

		public Task<List<ChronicleDto>> ListVersionsAsync(string domainName, string entityId) => Task.FromResult(new List<ChronicleDto>());

		public Task<Dictionary<string, object>> DeleteDraftAsync(string draftId) => Task.FromResult(new Dictionary<string, object>());

		public Task<Dictionary<string, object>> DeleteDraftsAsync(string domainName, string entityId) => Task.FromResult(new Dictionary<string, object>());
	}
}


