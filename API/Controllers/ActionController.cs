using Application.Actions;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ActionsController : ControllerBase
    {
        private readonly ActionService _actionService;

        public ActionsController(ActionService actionService)
        {
            _actionService = actionService;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var actions = await _actionService.ListActionsAsync();
            return Ok(actions);
        }

        [HttpPatch("{actionId}/layouts")]
        [HttpPatch("{actionId}/steps-layouts")]
        public async Task<IActionResult> UpdateLayouts(string actionId, [FromBody] UpdateLayoutsRequest request)
        {
            var layouts = request.Layouts.ValueKind == JsonValueKind.Undefined ||
                request.Layouts.ValueKind == JsonValueKind.Null
                    ? request.StepsLayouts
                    : request.Layouts;

            if (layouts.ValueKind == JsonValueKind.Undefined ||
                layouts.ValueKind == JsonValueKind.Null)
            {
                return BadRequest("layouts is required");
            }

            await _actionService.UpdateLayoutsAsync(actionId, layouts.GetRawText());
            return Ok();
        }

        [HttpGet("{actionId}/activities")]
        public async Task<IActionResult> ListActivities(string actionId)
        {
            var activities = await _actionService.ListActivitiesAsync(actionId);
            return Ok(activities);
        }

        [HttpPost("{actionId}/activities")]
        public async Task<IActionResult> CreateActivity(string actionId, [FromBody] CreateActivityRequest request)
        {
            var activity = await _actionService.CreateActivityAsync(
                actionId, 
                request.TargetCycleCount, 
                request.Configuration);
            return Ok(activity);
        }
    }

    public class CreateActivityRequest
    {
        public int TargetCycleCount { get; set; }
        public string? Configuration { get; set; }
    }

    public class UpdateLayoutsRequest
    {
        public JsonElement Layouts { get; set; }
        public JsonElement StepsLayouts { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class ActionActivitiesController : ControllerBase
    {
        private readonly ActionService _actionService;

        public ActionActivitiesController(ActionService actionService)
        {
            _actionService = actionService;
        }

        [HttpPatch("{id}/preferences")]
        public async Task<IActionResult> UpdatePreferences(string id, [FromBody] UpdatePreferencesRequest request)
        {
            await _actionService.UpdateActivityPreferencesAsync(
                id, 
                request.ChatOptionId, 
                request.ConversationProfileId, 
                request.ProviderId, 
                request.ModelId,
                request.CachedPreferences);
            return Ok();
        }

        [HttpPost("{id}/run")]
        public async Task<IActionResult> Run(string id)
        {
            await _actionService.RunActivityAsync(id);
            return Ok();
        }

        [HttpGet("{id}/logs")]
        public async Task<IActionResult> ListLogs(string id)
        {
            var logs = await _actionService.ListLogsAsync(id);
            return Ok(logs);
        }

        [HttpGet("{id}/report")]
        public async Task<IActionResult> GetReport(string id)
        {
            var report = await _actionService.GetReportAsync(id);
            return Ok(report);
        }

        [HttpPost("{id}/stop")]
        public async Task<IActionResult> Stop(string id)
        {
            await _actionService.StopActivityAsync(id);
            return Ok();
        }

        [HttpPost("{id}/pause")]
        public async Task<IActionResult> Pause(string id)
        {
            await _actionService.PauseActivityAsync(id);
            return Ok();
        }

        [HttpPost("{id}/resume")]
        public async Task<IActionResult> Resume(string id)
        {
            await _actionService.ResumeActivityAsync(id);
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            await _actionService.DeleteActivityAsync(id);
            return Ok();
        }
    }

    public class UpdatePreferencesRequest
    {
        public string? ChatOptionId { get; set; }
        public string? ConversationProfileId { get; set; }
        public string? ProviderId { get; set; }
        public string? ModelId { get; set; }
        public string? CachedPreferences { get; set; }
    }
}

