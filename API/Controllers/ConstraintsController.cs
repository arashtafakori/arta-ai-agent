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
				aiAgent = new { textFieldMax = Domain.DomainConstraints.TextFieldMaxLength,
                descriptionFieldMax = Domain.DomainConstraints.DescriptionFieldMaxLength }
			});
		}
	}
}


