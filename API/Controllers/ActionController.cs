using Application.Actions;
using Domain;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Linq;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ActionsController : ControllerBase
    {
        private readonly ActionService _actionService;
        private readonly Application.IChronicleClient _chronicleClient;

        public ActionsController(ActionService actionService, Application.IChronicleClient chronicleClient)
        {
            _actionService = actionService;
            _chronicleClient = chronicleClient;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var actions = await _actionService.ListActionsAsync();
            return Ok(actions);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateActionRequest request)
        {
            var action = await _actionService.CreateActionAsync(request.Name, request.Description);
            return Ok(action);
        }

        [HttpPatch("{actionId}")]
        public async Task<IActionResult> Update(string actionId, [FromBody] UpdateActionRequest request)
        {
            await _actionService.UpdateActionAsync(actionId, request.Name, request.Description);
            return Ok();
        }

        [HttpDelete("{actionId}")]
        public async Task<IActionResult> Delete(string actionId)
        {
            await _actionService.DeleteActionAsync(actionId);
            return Ok();
        }

        [HttpGet("{actionId}/setups")]
        public async Task<IActionResult> ListSetups(string actionId)
        {
            var setups = await _actionService.ListSetupsAsync(actionId);
            return Ok(setups);
        }

        [HttpPost("{actionId}/setups")]
        public async Task<IActionResult> CreateSetup(string actionId, [FromBody] UpsertActionSetupRequest request)
        {
            var objectsJson = StripNodePrompts(request.Nodes ?? request.Objects);
            var setup = ActionSetup.Create(
                actionId: actionId,
                name: request.Name,
                builtInValue: request.BuiltIn,
                objects: objectsJson,
                layouts: request.Layouts
            );
            var created = await _actionService.CreateSetupAsync(setup);
            return Ok(created);
        }

        [HttpPatch("{actionId}/setups/{setupId}")]
        public async Task<IActionResult> UpdateSetup(string actionId, string setupId, [FromBody] UpsertActionSetupRequest request)
        {
            var objectsJson = StripNodePrompts(request.Nodes ?? request.Objects);
            var setup = new ActionSetup(
                id: setupId,
                actionId: actionId,
                builtInValue: request.BuiltIn,
                name: request.Name,
                objects: objectsJson,
                layouts: request.Layouts,
                createdAt: request.CreatedAt ?? System.DateTime.UtcNow,
                updatedAt: System.DateTime.UtcNow
            );
            var updated = await _actionService.UpdateSetupAsync(setup);
            return Ok(updated);
        }

        [HttpPost("{actionId}/setups/{setupId}/duplicate")]
        public async Task<IActionResult> DuplicateSetup(string actionId, string setupId, [FromBody] DuplicateSetupRequest request)
        {
            var duplicated = await _actionService.DuplicateSetupAsync(setupId, request.Name);
            return Ok(duplicated);
        }

        [HttpDelete("{actionId}/setups/{setupId}")]
        public async Task<IActionResult> DeleteSetup(string actionId, string setupId)
        {
            await _actionService.DeleteSetupAsync(setupId);
            return Ok();
        }

        [HttpGet("{actionId}/history")]
        public async Task<IActionResult> GetActionHistory(string actionId)
        {
            var history = await _chronicleClient.ListDraftsAsync(Domain.DomainObjectsNames.Action, actionId);
            return Ok(history.OrderByDescending(h => h.CreatedAt));
        }

        [HttpDelete("{actionId}/history")]
        public async Task<IActionResult> DeleteActionHistory(string actionId)
        {
            await _chronicleClient.DeleteDraftsAsync(Domain.DomainObjectsNames.Action, actionId);
            return Ok();
        }

        [HttpDelete("{actionId}/history/{draftId}")]
        public async Task<IActionResult> DeleteActionHistoryItem(string actionId, string draftId)
        {
            await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok();
        }

        [HttpGet("{actionId}/setups/{setupId}/history")]
        public async Task<IActionResult> GetSetupHistory(string actionId, string setupId)
        {
            var history = await _chronicleClient.ListDraftsAsync(Domain.DomainObjectsNames.ActionSetup, setupId);
            return Ok(history.OrderByDescending(h => h.CreatedAt));
        }

        [HttpDelete("{actionId}/setups/{setupId}/history")]
        public async Task<IActionResult> DeleteSetupHistory(string actionId, string setupId)
        {
            await _chronicleClient.DeleteDraftsAsync(Domain.DomainObjectsNames.ActionSetup, setupId);
            return Ok();
        }

        [HttpDelete("{actionId}/setups/{setupId}/history/{draftId}")]
        public async Task<IActionResult> DeleteSetupHistoryItem(string actionId, string setupId, string draftId)
        {
            await _chronicleClient.DeleteDraftAsync(draftId);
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
                request.Setup);
            return Ok(activity);
        }

        private static string? StripNodePrompts(string? objectsJson)
        {
            if (string.IsNullOrWhiteSpace(objectsJson))
            {
                return objectsJson;
            }

            try
            {
                var node = JsonNode.Parse(objectsJson);
                if (node == null)
                {
                    return objectsJson;
                }
                RemovePromptRecursive(node);
                return node.ToJsonString();
            }
            catch (JsonException)
            {
                return objectsJson;
            }
        }

        private static void RemovePromptRecursive(JsonNode node)
        {
            if (node is JsonObject obj)
            {
                var keysToRemove = obj
                    .Select(kvp => kvp.Key)
                    .Where(key => string.Equals(key, "prompt", System.StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var key in keysToRemove)
                {
                    obj.Remove(key);
                }

                foreach (var child in obj.Select(kvp => kvp.Value).Where(v => v != null).ToList())
                {
                    RemovePromptRecursive(child!);
                }
            }
            else if (node is JsonArray arr)
            {
                foreach (var child in arr.Where(v => v != null).ToList())
                {
                    RemovePromptRecursive(child!);
                }
            }
        }
    }

    public class CreateActionRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
    }

    public class UpdateActionRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
    }

    public class CreateActivityRequest
    {
        public int TargetCycleCount { get; set; }
        public string? Setup { get; set; }
    }

    public class UpsertActionSetupRequest
    {
        public string Name { get; set; } = default!;
        public bool BuiltIn { get; set; }
        public string? Nodes { get; set; }
        public string? Objects { get; set; }
        public string? Layouts { get; set; }
        public System.DateTime? CreatedAt { get; set; }
    }

    public class DuplicateSetupRequest
    {
        public string Name { get; set; } = default!;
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

        [HttpPatch("{id}/setup")]
        public async Task<IActionResult> UpdateSetup(string id, [FromBody] UpdateSetupRequest request)
        {
            await _actionService.UpdateActivitySetupAsync(
                id,
                request.Setup,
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

    public class UpdateSetupRequest
    {
        public string? Setup { get; set; }
        public string? CachedPreferences { get; set; }
    }
}

