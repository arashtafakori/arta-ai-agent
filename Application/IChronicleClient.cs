using System.Threading.Tasks;

namespace Application
{
	public interface IChronicleClient
	{
		Task DraftAsync(string domainName, string entityId, string dataJson);
		Task<List<ChronicleDto>> ListDraftsAsync(string domainName, string entityId);
		Task<Dictionary<string, object>> DeleteDraftAsync(string draftId);
		Task<Dictionary<string, object>> DeleteDraftsAsync(string domainName, string entityId);
	}
}





