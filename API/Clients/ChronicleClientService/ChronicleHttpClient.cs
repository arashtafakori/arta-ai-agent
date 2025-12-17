using Application;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Artasoft.Utils.Api;
using API.Clients;

namespace API.ChronicleClientService
{
	public class ChronicleHttpClient : IChronicleClient
	{
		private readonly HttpClient _httpClient;
		private readonly string _baseUrl;
		private readonly IAccessTokenProvider _tokenProvider;
		private readonly string _serviceName;

		public ChronicleHttpClient(HttpClient httpClient, string baseUrl, IAccessTokenProvider tokenProvider, string serviceName)
		{
			_httpClient = httpClient;
			_baseUrl = baseUrl.TrimEnd('/');
			_tokenProvider = tokenProvider;
			_serviceName = serviceName;
		}

		public async Task DraftAsync(string domainName, string entityId, string dataJson)
		{
			var namespacedDomain = string.IsNullOrWhiteSpace(_serviceName) ? domainName : $"{_serviceName}.{domainName}";
			var url = $"{_baseUrl}/api/v1/chronicle/drafts";
			var payload = new { DomainName = namespacedDomain, EntityId = entityId, DataJson = dataJson };
			var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
			using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
			var authHeader = _tokenProvider.GetAuthorizationHeader();
			if (!string.IsNullOrWhiteSpace(authHeader))
			{
				request.Headers.TryAddWithoutValidation("Authorization", authHeader);
			}
            // Always set chronicle_profile when called from admin-server
            request.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
			using var res = await _httpClient.SendAsync(request);
			res.EnsureSuccessStatusCode();
		}

		public async Task<List<ChronicleDto>> ListDraftsAsync(string domainName, string entityId)
		{
			var namespacedDomain = string.IsNullOrWhiteSpace(_serviceName) ? domainName : $"{_serviceName}.{domainName}";
			var url = $"{_baseUrl}/api/v1/chronicle/drafts?domainName={Uri.EscapeDataString(namespacedDomain)}&entityId={Uri.EscapeDataString(entityId)}";
			using var request = new HttpRequestMessage(HttpMethod.Get, url);
			var authHeader = _tokenProvider.GetAuthorizationHeader();
			if (!string.IsNullOrWhiteSpace(authHeader))
			{
				request.Headers.TryAddWithoutValidation("Authorization", authHeader);
			}
			request.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
			using var res = await _httpClient.SendAsync(request);
			res.EnsureSuccessStatusCode();
			var payload = await res.Content.ReadAsStringAsync();
			var apiRes = JsonSerializer.Deserialize<ApiResponse<List<ChronicleDto>>>(payload, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			return apiRes?.Data ?? new List<ChronicleDto>();
		}

		public async Task<Dictionary<string, object>> DeleteDraftAsync(string draftId)
		{
			var url = $"{_baseUrl}/api/v1/chronicle/drafts/{Uri.EscapeDataString(draftId)}";
			using var request = new HttpRequestMessage(HttpMethod.Delete, url);
			var authHeader = _tokenProvider.GetAuthorizationHeader();
			if (!string.IsNullOrWhiteSpace(authHeader))
			{
				request.Headers.TryAddWithoutValidation("Authorization", authHeader);
			}
			request.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
			using var res = await _httpClient.SendAsync(request);
			res.EnsureSuccessStatusCode();
			var payload = await res.Content.ReadAsStringAsync();
			var apiRes = JsonSerializer.Deserialize<ApiResponse<Dictionary<string, object>>>(payload, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			return apiRes?.Data ?? new Dictionary<string, object>();
		}

		public async Task<Dictionary<string, object>> DeleteDraftsAsync(string domainName, string entityId)
		{
			var namespacedDomain = string.IsNullOrWhiteSpace(_serviceName) ? domainName : $"{_serviceName}.{domainName}";
			var url = $"{_baseUrl}/api/v1/chronicle/drafts?domainName={Uri.EscapeDataString(namespacedDomain)}&entityId={Uri.EscapeDataString(entityId)}";
			using var request = new HttpRequestMessage(HttpMethod.Delete, url);
			var authHeader = _tokenProvider.GetAuthorizationHeader();
			if (!string.IsNullOrWhiteSpace(authHeader))
			{
				request.Headers.TryAddWithoutValidation("Authorization", authHeader);
			}
			request.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
			using var res = await _httpClient.SendAsync(request);
			res.EnsureSuccessStatusCode();
			var payload = await res.Content.ReadAsStringAsync();
			var apiRes = JsonSerializer.Deserialize<ApiResponse<Dictionary<string, object>>>(payload, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			return apiRes?.Data ?? new Dictionary<string, object>();
		}

		public async Task<List<ChronicleDto>> ListVersionsAsync(string domainName, string entityId)
		{
			var namespacedDomain = string.IsNullOrWhiteSpace(_serviceName) ? domainName : $"{_serviceName}.{domainName}";
			var url = $"{_baseUrl}/api/v1/chronicle/versions?domainName={Uri.EscapeDataString(namespacedDomain)}&entityId={Uri.EscapeDataString(entityId)}";
			using var request = new HttpRequestMessage(HttpMethod.Get, url);
			var authHeader = _tokenProvider.GetAuthorizationHeader();
			if (!string.IsNullOrWhiteSpace(authHeader))
			{
				request.Headers.TryAddWithoutValidation("Authorization", authHeader);
			}
			request.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
			using var res = await _httpClient.SendAsync(request);
			res.EnsureSuccessStatusCode();
			var payload = await res.Content.ReadAsStringAsync();
			var apiRes = JsonSerializer.Deserialize<ApiResponse<List<ChronicleDto>>>(payload, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			return apiRes?.Data ?? new List<ChronicleDto>();
		}
	}
}









