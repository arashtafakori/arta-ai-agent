using API.Clients;
using Application;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Artasoft.Utils.Api;

namespace API.MediaClientService
{
    public interface IMediaClient
    {
        Task<MediaDtoLite?> GetByIdAsync(string id, bool includeDeleted = false);
        Task<MediaDtoLite?> UploadImageAsync(string filePath, string title, string? profile = null, List<string>? tagIds = null);
        Task<List<MediaDtoLite>> GetByListOfIdsAsync(List<string> ids, bool includeDeleted = false);
        Task<string?> GetTagIdByNameAsync(string name);
        Task<string?> CreateTagAsync(string name);
    }

    public class NoOpMediaClient : IMediaClient
    {
        public Task<MediaDtoLite?> GetByIdAsync(string id, bool includeDeleted = false) => Task.FromResult<MediaDtoLite?>(null);
        public Task<MediaDtoLite?> UploadImageAsync(string filePath, string title, string? profile = null, List<string>? tagIds = null) => Task.FromResult<MediaDtoLite?>(null);
        public Task<List<MediaDtoLite>> GetByListOfIdsAsync(List<string> ids, bool includeDeleted = false) => Task.FromResult(new List<MediaDtoLite>());
        public Task<string?> GetTagIdByNameAsync(string name) => Task.FromResult<string?>(null);
        public Task<string?> CreateTagAsync(string name) => Task.FromResult<string?>(null);
    }

    public class MediaHttpClient : IMediaClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private readonly IAccessTokenProvider _tokenProvider;

        public MediaHttpClient(HttpClient httpClient, string baseUrl, IAccessTokenProvider tokenProvider)
        {
            _httpClient = httpClient;
            _baseUrl = baseUrl.TrimEnd('/');
            _tokenProvider = tokenProvider;
        }

        public async Task<MediaDtoLite?> UploadImageAsync(string filePath, string title, string? profile = null, List<string>? tagIds = null)
        {
            if (string.IsNullOrWhiteSpace(_baseUrl)) return null;
            if (!File.Exists(filePath)) return null;

            var authHeader = _tokenProvider.GetAuthorizationHeader();
            if (!string.IsNullOrWhiteSpace(authHeader))
            {
                _httpClient.DefaultRequestHeaders.Remove("Authorization");
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authHeader);
            }

            using var content = new MultipartFormDataContent();
            var fileStream = File.OpenRead(filePath);
            var streamContent = new StreamContent(fileStream);
            content.Add(streamContent, "file", Path.GetFileName(filePath));
            if (!string.IsNullOrWhiteSpace(title))
            {
                content.Add(new StringContent(title), "title");
            }
            if (!string.IsNullOrWhiteSpace(profile))
            {
                content.Add(new StringContent(profile), "profile");
            }
            if (tagIds != null)
            {
                foreach (var tid in tagIds)
                {
                    if (!string.IsNullOrWhiteSpace(tid))
                    {
                        content.Add(new StringContent(tid), "tagIds");
                    }
                }
            }

            using var req = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/v1/media/upload")
            {
                Content = content
            };
            req.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
            using var res = await _httpClient.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            using var stream = await res.Content.ReadAsStreamAsync();
            var wrapper = await JsonSerializer.DeserializeAsync<ApiResponse<MediaServerDto>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (wrapper?.Data == null) return null;
            return new MediaDtoLite
            {
                Id = wrapper.Data.Id,
                Title = wrapper.Data.Title,
                MediaFiles = wrapper.Data.MediaFiles ?? new List<MediaFileDto>(),
                MediaReferences = wrapper.Data.MediaReferences ?? new List<MediaReferenceDto>()
            };
        }
        public async Task<string?> GetTagIdByNameAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(_baseUrl)) return null;
            var authHeader = _tokenProvider.GetAuthorizationHeader();
            if (!string.IsNullOrWhiteSpace(authHeader))
            {
                _httpClient.DefaultRequestHeaders.Remove("Authorization");
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authHeader);
            }

            using var req = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/api/v1/media-tags");
            req.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
            using var res = await _httpClient.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            using var stream = await res.Content.ReadAsStreamAsync();
            var wrapper = await JsonSerializer.DeserializeAsync<ApiResponse<List<MediaTagServerDto>>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            var items = wrapper?.Data ?? new List<MediaTagServerDto>();
            foreach (var t in items)
            {
                if (string.Equals(t.Name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return t.Id;
                }
            }
            return null;
        }

        public async Task<string?> CreateTagAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(_baseUrl)) return null;
            var authHeader = _tokenProvider.GetAuthorizationHeader();
            if (!string.IsNullOrWhiteSpace(authHeader))
            {
                _httpClient.DefaultRequestHeaders.Remove("Authorization");
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authHeader);
            }

            var payload = System.Text.Json.JsonSerializer.Serialize(new { name });
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/v1/media-tags")
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
            };
            req.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
            using var res = await _httpClient.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            using var stream = await res.Content.ReadAsStreamAsync();
            var wrapper = await JsonSerializer.DeserializeAsync<ApiResponse<MediaTagServerDto>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return wrapper?.Data?.Id;
        }

        public async Task<MediaDtoLite?> GetByIdAsync(string id, bool includeDeleted = false)
        {
            if (string.IsNullOrWhiteSpace(_baseUrl)) return null;
            var authHeader = _tokenProvider.GetAuthorizationHeader();
            if (!string.IsNullOrWhiteSpace(authHeader))
            {
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authHeader);
            }

            var url = $"{_baseUrl}/api/v1/media/{id}" + (includeDeleted ? "?includeDeleted=true" : string.Empty);
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
            using var res = await _httpClient.SendAsync(req);
            if (!res.IsSuccessStatusCode) return null;
            using var stream = await res.Content.ReadAsStreamAsync();
            var wrapper = await JsonSerializer.DeserializeAsync<ApiResponse<MediaServerDto>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (wrapper?.Data == null) return null;
            return new MediaDtoLite
            {
                Id = wrapper.Data.Id,
                Title = wrapper.Data.Title,
                MediaFiles = wrapper.Data.MediaFiles ?? new List<MediaFileDto>(),
                MediaReferences = wrapper.Data.MediaReferences ?? new List<MediaReferenceDto>()
            };
        }

        public async Task<List<MediaDtoLite>> GetByListOfIdsAsync(List<string> ids, bool includeDeleted = false)
        {
            var result = new List<MediaDtoLite>();
            if (string.IsNullOrWhiteSpace(_baseUrl)) return result;
            if (ids == null || ids.Count == 0) return result;

            var authHeader = _tokenProvider.GetAuthorizationHeader();
            if (!string.IsNullOrWhiteSpace(authHeader))
            {
                _httpClient.DefaultRequestHeaders.Remove("Authorization");
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authHeader);
            }

            var payload = System.Text.Json.JsonSerializer.Serialize(new { ids });
            var url = $"{_baseUrl}/api/v1/media/resolve" + (includeDeleted ? "?includeDeleted=true" : string.Empty);
            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json")
            };
            req.Headers.TryAddWithoutValidation("chronicle_profile", ProfileConstants.DefaultProfile);
            using var res = await _httpClient.SendAsync(req);
            if (!res.IsSuccessStatusCode) return result;
            using var stream = await res.Content.ReadAsStreamAsync();
            var wrapper = await JsonSerializer.DeserializeAsync<ApiResponse<List<MediaServerDto>>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (wrapper?.Data == null) return result;
            foreach (var m in wrapper.Data)
            {
                if (m == null || string.IsNullOrWhiteSpace(m.Id)) continue;
                result.Add(new MediaDtoLite
                {
                    Id = m.Id,
                    Title = m.Title,
                    MediaFiles = m.MediaFiles ?? new List<MediaFileDto>(),
                    MediaReferences = m.MediaReferences ?? new List<MediaReferenceDto>()
                });
            }
            return result;
        }
    }
}


