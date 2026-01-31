using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Actions;
using Domain;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/action-setups/{actionSetupId}/api-services/{apiServiceId}/api-endpoints")]
    public class ApiEndpointsController : ControllerBase
    {
        private readonly ApiEndpointService _apiEndpointService;
        private readonly Application.IChronicleClient _chronicleClient;

        public ApiEndpointsController(ApiEndpointService apiEndpointService, Application.IChronicleClient chronicleClient)
        {
            _apiEndpointService = apiEndpointService;
            _chronicleClient = chronicleClient;
        }

        [HttpGet]
        public async Task<IActionResult> List(string actionSetupId, string apiServiceId)
        {
            var endpoints = await _apiEndpointService.ListByApiServiceIdAsync(apiServiceId);
            return Ok(endpoints);
        }

        [HttpPost]
        public async Task<IActionResult> Create(string actionSetupId, string apiServiceId, [FromBody] UpsertApiEndpointRequest request)
        {
            var endpoint = await _apiEndpointService.CreateAsync(apiServiceId, request.Name, request.Description, request.Type, request.Definition);
            return Ok(endpoint);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string actionSetupId, string apiServiceId, string id, [FromBody] UpsertApiEndpointRequest request)
        {
            await _apiEndpointService.UpdateAsync(id, request.Name, request.Description, request.Type, request.Definition);
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string actionSetupId, string apiServiceId, string id)
        {
            await _apiEndpointService.DeleteAsync(id);
            return Ok();
        }

        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetHistory(string actionSetupId, string apiServiceId, string id)
        {
            var history = await _chronicleClient.ListDraftsAsync(DomainObjectsNames.ApiEndpoint, id);
            return Ok(history.OrderByDescending(h => h.CreatedAt));
        }
    }

    public class UpsertApiEndpointRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public string Type { get; set; } = default!;
        public string? Definition { get; set; }
    }
}


