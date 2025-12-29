using Application.Actions;
using Microsoft.AspNetCore.Mvc;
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

        [HttpGet("{actionId}/activities")]
        public async Task<IActionResult> ListActivities(string actionId)
        {
            var activities = await _actionService.ListActivitiesAsync(actionId);
            return Ok(activities);
        }

        [HttpPost("{actionId}/start")]
        public async Task<IActionResult> StartActivity(string actionId, [FromBody] StartActivityRequest request)
        {
            var activity = await _actionService.StartActivityAsync(
                actionId, 
                request.ExecutionPlan, 
                request.Profile, 
                request.AiProviderId, 
                request.ModelId);
            return Ok(activity);
        }
    }

    public class StartActivityRequest
    {
        public string? ExecutionPlan { get; set; }
        public string Profile { get; set; } = string.Empty;
        public string AiProviderId { get; set; } = string.Empty;
        public string ModelId { get; set; } = string.Empty;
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

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            await _actionService.DeleteActivityAsync(id);
            return Ok();
        }
    }
}

