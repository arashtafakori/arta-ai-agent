using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Actions;
using Domain;
using Artasoft.Utils.Application;

namespace Application.Actions
{
    public class ActionService
    {
        private readonly IActionRepository _actionRepository;
        private readonly IActionSetupRepository _setupRepository;
        private readonly IActionActivityRepository _activityRepository;
        private readonly IActionActivityLogRepository _logRepository;
        private readonly IActionActivityReportRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IEnumerable<IAction> _actions;
        private readonly ActionRunner _actionRunner;
        private readonly IChronicleClient _chronicleClient;
        private readonly Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> _localizer;

        public ActionService(
            IActionRepository actionRepository,
            IActionSetupRepository setupRepository,
            IActionActivityRepository activityRepository,
            IActionActivityLogRepository logRepository,
            IActionActivityReportRepository reportRepository,
            ICurrentUserService currentUser,
            IEnumerable<IAction> actions,
            ActionRunner actionRunner,
            IChronicleClient chronicleClient,
            Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> localizer)
        {
            _actionRepository = actionRepository;
            _setupRepository = setupRepository;
            _activityRepository = activityRepository;
            _logRepository = logRepository;
            _reportRepository = reportRepository;
            _currentUser = currentUser;
            _actions = actions;
            _actionRunner = actionRunner;
            _chronicleClient = chronicleClient;
            _localizer = localizer;
        }

        public async Task<IEnumerable<Domain.Action>> ListActionsAsync()
        {
            return await _actionRepository.GetAllAsync();
        }

        public async Task<Domain.Action> CreateActionAsync(string name, string? description)
        {
            var existing = await _actionRepository.GetAllAsync();
            if (existing.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action name must be unique");
            }

            var action = Domain.Action.Create(name, description);
            await _actionRepository.AddAsync(action);

            var defaultSetup = ActionSetup.Create(
                actionId: action.Id,
                name: "Default",
                builtInValue: true
            );
            await _setupRepository.AddAsync(defaultSetup);

            var actionJson = SerializeActionSnapshot(action);
            var actionEnhanced = AddAction(actionJson, _localizer["ActionCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, actionEnhanced);

            var setupJson = SerializeSetupSnapshot(defaultSetup);
            var setupEnhanced = AddAction(setupJson, _localizer["ActionSetupCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionSetup, defaultSetup.Id, setupEnhanced);

            return action;
        }

        public async Task UpdateActionAsync(string actionId, string name, string? description)
        {
            var action = await _actionRepository.GetByIdAsync(actionId);
            if (action == null) throw new EntityNotFoundApplicationException("Action not found");

            var all = await _actionRepository.GetAllAsync();
            if (all.Any(a => a.Id != actionId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action name must be unique");
            }

            action.UpdateBase(name, description);
            await _actionRepository.UpdateAsync(action);

            var json = SerializeActionSnapshot(action);
            var enhanced = AddAction(json, _localizer["ActionUpdated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, enhanced);
        }

        public async Task DeleteActionAsync(string actionId)
        {
            var action = await _actionRepository.GetByIdAsync(actionId);
            if (action == null) return;

            var activities = await _activityRepository.GetByActionIdAsync(actionId);
            if (activities.Any(a => !string.Equals(a.Status, "Stopped", StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Cannot delete action while activities have been run");
            }

            foreach (var activity in activities)
            {
                await _logRepository.DeleteByActivityIdAsync(activity.Id);
                await _reportRepository.DeleteByActivityIdAsync(activity.Id);
                await _activityRepository.DeleteAsync(activity.Id);
            }

            var setups = await _setupRepository.GetByActionIdAsync(actionId);
            foreach (var setup in setups)
            {
                await _setupRepository.DeleteAsync(setup.Id);
                var setupJson = SerializeSetupSnapshot(setup, deleted: true);
                var setupEnhanced = AddAction(setupJson, _localizer["ActionSetupDeleted"]);
                _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionSetup, setup.Id, setupEnhanced);
            }

            await _actionRepository.DeleteAsync(actionId);

            var json = SerializeActionSnapshot(action, deleted: true);
            var enhanced = AddAction(json, _localizer["ActionDeleted"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, enhanced);
        }

        public async Task<IEnumerable<ActionSetup>> ListSetupsAsync(string actionId)
        {
            return await _setupRepository.GetByActionIdAsync(actionId);
        }

        public async Task<ActionSetup> CreateSetupAsync(ActionSetup setup)
        {
            var existing = await _setupRepository.GetByActionIdAsync(setup.ActionId);
            if (existing.Any(s => string.Equals(s.Name, setup.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Setup name must be unique per action");
            }

            await _setupRepository.AddAsync(setup);

            var json = SerializeSetupSnapshot(setup);
            var enhanced = AddAction(json, _localizer["ActionSetupCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionSetup, setup.Id, enhanced);

            return setup;
        }

        public async Task<ActionSetup> UpdateSetupAsync(ActionSetup setup)
        {
            var current = await _setupRepository.GetByIdAsync(setup.Id);
            if (current == null) throw new EntityNotFoundApplicationException("Action setup not found");

            var existing = await _setupRepository.GetByActionIdAsync(setup.ActionId);
            if (existing.Any(s => s.Id != setup.Id && string.Equals(s.Name, setup.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Setup name must be unique per action");
            }

            await _setupRepository.UpdateAsync(setup);

            var json = SerializeSetupSnapshot(setup);
            var enhanced = AddAction(json, _localizer["ActionSetupUpdated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionSetup, setup.Id, enhanced);

            return setup;
        }

        public async Task<ActionSetup> DuplicateSetupAsync(string setupId, string newName)
        {
            var setup = await _setupRepository.GetByIdAsync(setupId);
            if (setup == null) throw new EntityNotFoundApplicationException("Action setup not found");

            var existing = await _setupRepository.GetByActionIdAsync(setup.ActionId);
            if (existing.Any(s => string.Equals(s.Name, newName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Setup name must be unique per action");
            }

            var copy = ActionSetup.Create(
                actionId: setup.ActionId,
                name: newName,
                builtInValue: false,
                chatOptionId: setup.ChatOptionId,
                conversationProfileId: setup.ConversationProfileId,
                providerId: setup.ProviderId,
                modelId: setup.ModelId,
                chatOptionSetup: setup.ChatOptionSetup,
                conversationProfileSetup: setup.ConversationProfileSetup,
                steps: setup.Steps,
                layouts: setup.Layouts
            );
            await _setupRepository.AddAsync(copy);

            var json = SerializeSetupSnapshot(copy);
            var enhanced = AddAction(json, _localizer["ActionSetupDuplicated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionSetup, copy.Id, enhanced);

            return copy;
        }

        public async Task DeleteSetupAsync(string setupId)
        {
            var setup = await _setupRepository.GetByIdAsync(setupId);
            if (setup == null) return;
            if (setup.BuiltIn)
            {
                throw new ApplicationValidationException("Cannot delete a builtIn setup");
            }
            await _setupRepository.DeleteAsync(setupId);

            var json = SerializeSetupSnapshot(setup, deleted: true);
            var enhanced = AddAction(json, _localizer["ActionSetupDeleted"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionSetup, setup.Id, enhanced);
        }

        public async Task<IEnumerable<ActionActivity>> ListActivitiesAsync(string actionId)
        {
            return await _activityRepository.GetByActionIdAsync(actionId);
        }

        public async Task<IEnumerable<ActionActivityLog>> ListLogsAsync(string activityId)
        {
            return await _logRepository.GetByActivityIdAsync(activityId);
        }

        public async Task<ActionActivity> CreateActivityAsync(string actionId, int targetCycleCount, string? setup)
        {
            var activity = ActionActivity.Create(actionId, targetCycleCount: targetCycleCount, setup: setup);
            
            // Outdate all other activities of the same action
            var otherActivities = await _activityRepository.GetByActionIdAsync(actionId);
            foreach (var other in otherActivities.Where(a => !a.IsClosed))
            {
                await _actionRunner.StopAsync(other.Id);
                other.Outdate();
                await _activityRepository.UpdateAsync(other);
            }

            await _activityRepository.AddAsync(activity);
            return activity;
        }

        public async Task UpdateActivitySetupAsync(
            string activityId,
            string? setup,
            string? cachedPreferences = null)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            activity.UpdateSetup(setup, cachedPreferences);
            await _activityRepository.UpdateAsync(activity);
        }

        public async Task RunActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            if (activity.IsClosed) throw new ApplicationValidationException("Cannot run a closed activity");

            var setupRequirements = ParseSetup(activity.Setup);
            if (string.IsNullOrEmpty(setupRequirements.ChatOptionId) ||
                string.IsNullOrEmpty(setupRequirements.ProviderId) ||
                string.IsNullOrEmpty(setupRequirements.ModelId))
            {
                throw new ApplicationValidationException("Provider, Model, and Chat Option must be assigned before running the activity.");
            }

            var action = await _actionRepository.GetByIdAsync(activity.ActionId);
            if (action == null) throw new EntityNotFoundApplicationException("Action not found");

            // Outdate all other activities of the same action
            var otherActivities = await _activityRepository.GetByActionIdAsync(activity.ActionId);
            foreach (var other in otherActivities.Where(a => a.Id != activity.Id && !a.IsClosed))
            {
                await _actionRunner.StopAsync(other.Id);
                other.Outdate();
                await _activityRepository.UpdateAsync(other);
            }

            var concreteAction = ResolveConcreteAction(action);
            if (concreteAction == null) throw new ApplicationValidationException("Action implementation not found");

            _actionRunner.Run(activity, concreteAction);
            activity.UpdateStatus("Running");
            await _activityRepository.UpdateAsync(activity);
        }

        public async Task StopActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) return;

            await _actionRunner.StopAsync(activityId);
            activity.UpdateStatus("Stopped");
            await _activityRepository.UpdateAsync(activity);
        }

        public async Task PauseActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) return;

            _actionRunner.Pause(activityId);
            activity.UpdateStatus("Paused");
            await _activityRepository.UpdateAsync(activity);
        }

        public async Task ResumeActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) return;

            var action = await _actionRepository.GetByIdAsync(activity.ActionId);
            if (action == null) throw new EntityNotFoundApplicationException("Action not found");

            var concreteAction = ResolveConcreteAction(action);
            if (concreteAction == null) throw new ApplicationValidationException("Action implementation not found");

            _actionRunner.Resume(activity, concreteAction);
            activity.UpdateStatus("Running");
            await _activityRepository.UpdateAsync(activity);
        }

        public async Task<ActionActivityReport> GetReportAsync(string activityId)
        {
            var report = await _reportRepository.GetByActivityIdAsync(activityId);
            if (report != null) return report;

            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            var logs = await _logRepository.GetByActivityIdAsync(activityId);
            
            // This is a fallback report if one doesn't exist in DB
            return new ActionActivityReport
            {
                Id = Guid.NewGuid().ToString(),
                ActionId = activity.ActionId,
                ActionActivityId = activity.Id,
                Summary = new ActionReportSummary
                {
                    Total = activity.TargetCycleCount,
                    Passed = logs.Count(l => l.Log?.Contains("\"status\":\"succeeded\"") == true),
                    Failed = logs.Count(l => l.Log?.Contains("\"status\":\"failed\"") == true),
                },
                Cycles = logs.Select(l => new CycleReportItem
                {
                    // Status parsing logic...
                    Status = l.Log?.Contains("\"status\":\"succeeded\"") == true ? "succeeded" : "failed"
                }).ToList()
            };
        }

        public async Task DeleteActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            if (activity.Status == "Running" || activity.Status == "Paused")
            {
                throw new ApplicationValidationException("Cannot delete a running or paused activity");
            }

            await _logRepository.DeleteByActivityIdAsync(activityId);
            await _reportRepository.DeleteByActivityIdAsync(activityId);
            await _activityRepository.DeleteAsync(activityId);
        }

        private IAction? ResolveConcreteAction(Domain.Action action)
        {
            var byName = _actions.FirstOrDefault(a => string.Equals(a.ActionType, action.Name, StringComparison.OrdinalIgnoreCase));
            if (byName != null) return byName;

            return _actions.Count() == 1 ? _actions.First() : null;
        }

        private static string SerializeActionSnapshot(Domain.Action action, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = action.Id,
                ["name"] = action.Name,
                ["description"] = action.Description
            };
            if (deleted)
            {
                payload["deleted"] = true;
            }
            return System.Text.Json.JsonSerializer.Serialize(payload);
        }

        private static string SerializeSetupSnapshot(ActionSetup setup, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = setup.Id,
                ["actionId"] = setup.ActionId,
                ["name"] = setup.Name,
                ["builtIn"] = setup.BuiltIn,
                ["chatOptionId"] = setup.ChatOptionId,
                ["conversationProfileId"] = setup.ConversationProfileId,
                ["providerId"] = setup.ProviderId,
                ["modelId"] = setup.ModelId,
                ["chatOptionSetup"] = setup.ChatOptionSetup,
                ["conversationProfileSetup"] = setup.ConversationProfileSetup,
                ["steps"] = setup.Steps,
                ["layouts"] = setup.Layouts
            };
            if (deleted)
            {
                payload["deleted"] = true;
            }
            return System.Text.Json.JsonSerializer.Serialize(payload);
        }

        private static string AddAction(string snapshotJson, string actionMessage)
        {
            try
            {
                var snapshot = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(snapshotJson);
                if (snapshot != null)
                {
                    snapshot["action"] = actionMessage;
                    return System.Text.Json.JsonSerializer.Serialize(snapshot);
                }
            }
            catch { }
            return snapshotJson;
        }

        private static (string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ParseSetup(string? setupJson)
        {
            if (string.IsNullOrWhiteSpace(setupJson))
            {
                return (null, null, null, null);
            }

            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(setupJson);
                var root = doc.RootElement;
                return (
                    root.TryGetProperty("ChatOptionId", out var chatOptionId) && chatOptionId.ValueKind == System.Text.Json.JsonValueKind.String ? chatOptionId.GetString() : null,
                    root.TryGetProperty("ConversationProfileId", out var conversationProfileId) && conversationProfileId.ValueKind == System.Text.Json.JsonValueKind.String ? conversationProfileId.GetString() : null,
                    root.TryGetProperty("ProviderId", out var providerId) && providerId.ValueKind == System.Text.Json.JsonValueKind.String ? providerId.GetString() : null,
                    root.TryGetProperty("ModelId", out var modelId) && modelId.ValueKind == System.Text.Json.JsonValueKind.String ? modelId.GetString() : null
                );
            }
            catch
            {
                return (null, null, null, null);
            }
        }
    }
}

