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
    public class ActionCategoriesController : ControllerBase
    {
        private readonly ActionCategoryService _actionCategoryService;
        private readonly Application.IChronicleClient _chronicleClient;

        public ActionCategoriesController(ActionCategoryService actionCategoryService, Application.IChronicleClient chronicleClient)
        {
            _actionCategoryService = actionCategoryService;
            _chronicleClient = chronicleClient;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var actionCategories = await _actionCategoryService.ListActionCategoriesAsync();
            return Ok(actionCategories);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateActionCategoryRequest request)
        {
            var actionCategory = await _actionCategoryService.CreateActionCategoryAsync(request.Name, request.Description);
            return Ok(actionCategory);
        }

        [HttpPatch("{actionCategoryId}")]
        public async Task<IActionResult> Update(string actionCategoryId, [FromBody] UpdateActionCategoryRequest request)
        {
            await _actionCategoryService.UpdateActionCategoryAsync(actionCategoryId, request.Name, request.Description);
            return Ok();
        }

        [HttpDelete("{actionCategoryId}")]
        public async Task<IActionResult> Delete(string actionCategoryId)
        {
            await _actionCategoryService.DeleteActionCategoryAsync(actionCategoryId);
            return Ok();
        }

        [HttpGet("{actionCategoryId}/actions")]
        public async Task<IActionResult> ListActions(string actionCategoryId)
        {
            var actions = await _actionCategoryService.ListActionsAsync(actionCategoryId);
            return Ok(actions);
        }

        [HttpPost("{actionCategoryId}/actions")]
        public async Task<IActionResult> CreateAction(string actionCategoryId, [FromBody] UpsertActionRequest request)
        {
            var objectsJson = StripNodePrompts(request.Nodes ?? request.Objects);
            var action = Domain.Action.Create(
                actionCategoryId: actionCategoryId,
                name: request.Name,
                builtInValue: request.BuiltIn,
                objects: objectsJson,
                layouts: request.Layouts
            );
            var created = await _actionCategoryService.CreateActionAsync(action);
            return Ok(created);
        }

        [HttpPatch("{actionCategoryId}/actions/{actionId}")]
        public async Task<IActionResult> UpdateAction(string actionCategoryId, string actionId, [FromBody] UpsertActionRequest request)
        {
            var objectsJson = StripNodePrompts(request.Nodes ?? request.Objects);
            var action = new Domain.Action(
                id: actionId,
                actionCategoryId: actionCategoryId,
                builtInValue: request.BuiltIn,
                name: request.Name,
                objects: objectsJson,
                layouts: request.Layouts,
                createdAt: request.CreatedAt ?? System.DateTime.UtcNow,
                updatedAt: System.DateTime.UtcNow
            );
            var updated = await _actionCategoryService.UpdateActionAsync(action);
            return Ok(updated);
        }

        [HttpPost("{actionCategoryId}/actions/{actionId}/duplicate")]
        public async Task<IActionResult> DuplicateAction(string actionCategoryId, string actionId, [FromBody] DuplicateActionRequest request)
        {
            var duplicated = await _actionCategoryService.DuplicateActionAsync(actionId, request.Name);
            return Ok(duplicated);
        }

        [HttpDelete("{actionCategoryId}/actions/{actionId}")]
        public async Task<IActionResult> DeleteAction(string actionCategoryId, string actionId)
        {
            await _actionCategoryService.DeleteActionAsync(actionId);
            return Ok();
        }

        [HttpGet("{actionCategoryId}/history")]
        public async Task<IActionResult> GetActionCategoryHistory(string actionCategoryId)
        {
            var history = await _chronicleClient.ListDraftsAsync(Domain.DomainObjectsNames.ActionCategory, actionCategoryId);
            return Ok(history.OrderByDescending(h => h.CreatedAt));
        }

        [HttpDelete("{actionCategoryId}/history")]
        public async Task<IActionResult> DeleteActionCategoryHistory(string actionCategoryId)
        {
            await _chronicleClient.DeleteDraftsAsync(Domain.DomainObjectsNames.ActionCategory, actionCategoryId);
            return Ok();
        }

        [HttpDelete("{actionCategoryId}/history/{draftId}")]
        public async Task<IActionResult> DeleteActionCategoryHistoryItem(string actionCategoryId, string draftId)
        {
            await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok();
        }

        [HttpGet("{actionCategoryId}/actions/{actionId}/history")]
        public async Task<IActionResult> GetActionHistory(string actionCategoryId, string actionId)
        {
            var history = await _chronicleClient.ListDraftsAsync(Domain.DomainObjectsNames.Action, actionId);
            return Ok(history.OrderByDescending(h => h.CreatedAt));
        }

        [HttpDelete("{actionCategoryId}/actions/{actionId}/history")]
        public async Task<IActionResult> DeleteActionHistory(string actionCategoryId, string actionId)
        {
            await _chronicleClient.DeleteDraftsAsync(Domain.DomainObjectsNames.Action, actionId);
            return Ok();
        }

        [HttpDelete("{actionCategoryId}/actions/{actionId}/history/{draftId}")]
        public async Task<IActionResult> DeleteActionHistoryItem(string actionCategoryId, string actionId, string draftId)
        {
            await _chronicleClient.DeleteDraftAsync(draftId);
            return Ok();
        }

        [HttpGet("{actionCategoryId}/activities")]
        public async Task<IActionResult> ListActivities(string actionCategoryId)
        {
            var activities = await _actionCategoryService.ListActivitiesAsync(actionCategoryId);
            return Ok(activities);
        }

        [HttpPost("{actionCategoryId}/activities")]
        public async Task<IActionResult> CreateActivity(string actionCategoryId, [FromBody] CreateActivityRequest request)
        {
            var activity = await _actionCategoryService.CreateActivityAsync(
                actionCategoryId, 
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

    public class CreateActionCategoryRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
    }

    public class UpdateActionCategoryRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
    }

    public class CreateActivityRequest
    {
        public int TargetCycleCount { get; set; }
        public string? Setup { get; set; }
    }

    public class UpsertActionRequest
    {
        public string Name { get; set; } = default!;
        public bool BuiltIn { get; set; }
        public string? Nodes { get; set; }
        public string? Objects { get; set; }
        public string? Layouts { get; set; }
        public System.DateTime? CreatedAt { get; set; }
    }

    public class DuplicateActionRequest
    {
        public string Name { get; set; } = default!;
    }

    [ApiController]
    [Route("api/[controller]")]
    public class ActionActivitiesController : ControllerBase
    {
        private readonly ActionCategoryService _actionCategoryService;

        public ActionActivitiesController(ActionCategoryService actionCategoryService)
        {
            _actionCategoryService = actionCategoryService;
        }

        [HttpPatch("{id}/setup")]
        public async Task<IActionResult> UpdateSetup(string id, [FromBody] UpdateSetupRequest request)
        {
            await _actionCategoryService.UpdateActivitySetupAsync(
                id,
                request.Setup,
                request.CachedPreferences);
            return Ok();
        }

        [HttpPost("{id}/run")]
        public async Task<IActionResult> Run(string id)
        {
            await _actionCategoryService.RunActivityAsync(id);
            return Ok();
        }

        [HttpGet("{id}/logs")]
        public async Task<IActionResult> ListLogs(string id)
        {
            var logs = await _actionCategoryService.ListLogsAsync(id);
            return Ok(logs);
        }

        [HttpGet("{id}/report")]
        public async Task<IActionResult> GetReport(string id)
        {
            var report = await _actionCategoryService.GetReportAsync(id);
            return Ok(report);
        }

        [HttpPost("{id}/stop")]
        public async Task<IActionResult> Stop(string id)
        {
            await _actionCategoryService.StopActivityAsync(id);
            return Ok();
        }

        [HttpPost("{id}/pause")]
        public async Task<IActionResult> Pause(string id)
        {
            await _actionCategoryService.PauseActivityAsync(id);
            return Ok();
        }

        [HttpPost("{id}/resume")]
        public async Task<IActionResult> Resume(string id)
        {
            await _actionCategoryService.ResumeActivityAsync(id);
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            await _actionCategoryService.DeleteActivityAsync(id);
            return Ok();
        }
    }

    public class UpdateSetupRequest
    {
        public string? Setup { get; set; }
        public string? CachedPreferences { get; set; }
    }
}

