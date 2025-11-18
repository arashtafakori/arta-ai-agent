using Application;
using System.Security.Claims;

namespace API.Services
{
	public class CurrentUserService : ICurrentUserService
	{
		private readonly IHttpContextAccessor _httpContextAccessor;

		public CurrentUserService(IHttpContextAccessor httpContextAccessor)
		{
			_httpContextAccessor = httpContextAccessor;
		}

		public string? UserId
		{
			get
			{
				var user = _httpContextAccessor.HttpContext?.User;
				return user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
					?? user?.FindFirst("sub")?.Value
					?? user?.FindFirst("user_id")?.Value;
			}
		}
	}
}





