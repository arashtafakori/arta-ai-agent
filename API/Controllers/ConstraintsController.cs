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
                generalFileds = new
                {
                    length10 = Domain.DomainConstraints.Length10,
                    length25 = Domain.DomainConstraints.Length25,
                    length50 = Domain.DomainConstraints.Length50,
                    length100 = Domain.DomainConstraints.Length100,
                    length250 = Domain.DomainConstraints.Length250,
                    length500 = Domain.DomainConstraints.Length500,
                    length1000 = Domain.DomainConstraints.Length1000,
                    length2000 = Domain.DomainConstraints.Length2000,
                    length5000 = Domain.DomainConstraints.Length5000,
                    length10000 = Domain.DomainConstraints.Length10000,
                    length20000 = Domain.DomainConstraints.Length20000
                }
            });
        }
	}
}


