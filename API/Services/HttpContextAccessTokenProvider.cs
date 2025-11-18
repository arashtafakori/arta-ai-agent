using Application;
using Microsoft.Extensions.Configuration;

namespace API.Services
{
	public class HttpContextAccessTokenProvider : IAccessTokenProvider
	{
		private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public HttpContextAccessTokenProvider(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
		{
			_httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
		}

        public string? GetAuthorizationHeader()
        {
            // Prefer HTTP context header when present
            var fromHttp = _httpContextAccessor.HttpContext?.Request?.Headers["Authorization"].ToString();
            if (!string.IsNullOrWhiteSpace(fromHttp)) return fromHttp;

            // Fallback for background jobs (e.g., seeders): use IDENTITY_SIGNING_KEY
            var signingKey = System.Environment.GetEnvironmentVariable("IDENTITY_SIGNING_KEY")
                             ?? _configuration["Identity:SigningKey"];
            if (!string.IsNullOrWhiteSpace(signingKey))
            {
                return signingKey.StartsWith("Bearer ", System.StringComparison.OrdinalIgnoreCase)
                    ? signingKey
                    : $"Bearer {signingKey}";
            }
            return null;
        }
	}
}














