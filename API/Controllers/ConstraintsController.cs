using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
	[ApiController]
	[Route("api/v1/constraints")]
	public class ConstraintsController : ControllerBase
	{
		[HttpGet]
		public IActionResult Get()
		{
			return Ok(new
			{
				aiAgent = new { nameMax = Domain.DomainConstraints.AiAgentEntity.NameMaxLength, apiKeyMax = Domain.DomainConstraints.AiAgentEntity.ApiKeyMaxLength }
			});
		}
	}
}


