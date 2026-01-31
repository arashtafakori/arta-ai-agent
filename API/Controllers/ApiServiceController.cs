using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Actions;
using Domain;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/action-setups/{actionSetupId}/api-services")]
    public class ApiServicesController : ControllerBase
    {
        private readonly ApiServiceService _apiServiceService;
        private readonly Application.IChronicleClient _chronicleClient;

        public ApiServicesController(ApiServiceService apiServiceService, Application.IChronicleClient chronicleClient)
        {
            _apiServiceService = apiServiceService;
            _chronicleClient = chronicleClient;
        }

        [HttpGet]
        public async Task<IActionResult> List(string actionSetupId)
        {
            var services = await _apiServiceService.ListByActionSetupIdAsync(actionSetupId);
            return Ok(services);
        }

        [HttpPost]
        public async Task<IActionResult> Create(string actionSetupId, [FromBody] UpsertApiServiceRequest request)
        {
            var service = await _apiServiceService.CreateAsync(actionSetupId, request.Name, request.Description, request.BaseUrl);
            return Ok(service);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string actionSetupId, string id, [FromBody] UpsertApiServiceRequest request)
        {
            await _apiServiceService.UpdateAsync(id, request.Name, request.Description, request.BaseUrl);
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string actionSetupId, string id)
        {
            await _apiServiceService.DeleteAsync(id);
            return Ok();
        }

        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetHistory(string actionSetupId, string id)
        {
            var history = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.ApiService, id);
            return Ok(history.OrderByDescending(h => h.CreatedAt));
        }
    }

    public class UpsertApiServiceRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public string BaseUrl { get; set; } = default!;
    }
}

