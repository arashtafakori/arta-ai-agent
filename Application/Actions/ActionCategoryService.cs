using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Actions;
using Domain;
using ActionEntity = Domain.Action;
using Artasoft.Utils.Application;

namespace Application.Actions
{
    public class ActionCategoryService
    {
        private readonly IActionCategoryRepository _actionCategoryRepository;
        private readonly IActionRepository _actionRepository;
        private readonly IActionActivityRepository _activityRepository;
        private readonly IActionActivityLogRepository _logRepository;
        private readonly IActionActivityReportRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IEnumerable<IAction> _actions;
        private readonly ActionRunner _actionRunner;
        private readonly IChronicleClient _chronicleClient;
        private readonly Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> _localizer;

        public ActionCategoryService(
            IActionCategoryRepository actionCategoryRepository,
            IActionRepository actionRepository,
            IActionActivityRepository activityRepository,
            IActionActivityLogRepository logRepository,
            IActionActivityReportRepository reportRepository,
            ICurrentUserService currentUser,
            IEnumerable<IAction> actions,
            ActionRunner actionRunner,
            IChronicleClient chronicleClient,
            Microsoft.Extensions.Localization.IStringLocalizer<SharedResources> localizer)
        {
            _actionCategoryRepository = actionCategoryRepository;
            _actionRepository = actionRepository;
            _activityRepository = activityRepository;
            _logRepository = logRepository;
            _reportRepository = reportRepository;
            _currentUser = currentUser;
            _actions = actions;
            _actionRunner = actionRunner;
            _chronicleClient = chronicleClient;
            _localizer = localizer;
        }

        public async Task<IEnumerable<Domain.ActionCategory>> ListActionCategoriesAsync()
        {
            return await _actionCategoryRepository.GetAllAsync();
        }

        public async Task<Domain.ActionCategory> CreateActionCategoryAsync(string name, string? description)
        {
            var existing = await _actionCategoryRepository.GetAllAsync();
            if (existing.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action category name must be unique");
            }

            var actionCategory = Domain.ActionCategory.Create(name, description, builtIn: false);
            await _actionCategoryRepository.AddAsync(actionCategory);

            var defaultAction = ActionEntity.Create(
                actionCategoryId: actionCategory.Id,
                name: "Default",
                builtInValue: true
            );
            await _actionRepository.AddAsync(defaultAction);

            var actionCategoryJson = SerializeActionCategorySnapshot(actionCategory);
            var actionCategoryEnhanced = AddAction(actionCategoryJson, _localizer["ActionCategoryCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionCategory, actionCategory.Id, actionCategoryEnhanced);

            var actionJson = SerializeActionSnapshot(defaultAction);
            var actionEnhanced = AddAction(actionJson, _localizer["ActionCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, defaultAction.Id, actionEnhanced);

            return actionCategory;
        }

        public async Task UpdateActionCategoryAsync(string actionCategoryId, string name, string? description)
        {
            var actionCategory = await _actionCategoryRepository.GetByIdAsync(actionCategoryId);
            if (actionCategory == null) throw new EntityNotFoundApplicationException("Action category not found");

            var all = await _actionCategoryRepository.GetAllAsync();
            if (all.Any(a => a.Id != actionCategoryId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action category name must be unique");
            }

            actionCategory.UpdateBase(name, description);
            await _actionCategoryRepository.UpdateAsync(actionCategory);

            var json = SerializeActionCategorySnapshot(actionCategory);
            var enhanced = AddAction(json, _localizer["ActionCategoryUpdated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionCategory, actionCategory.Id, enhanced);
        }

        public async Task DeleteActionCategoryAsync(string actionCategoryId)
        {
            var actionCategory = await _actionCategoryRepository.GetByIdAsync(actionCategoryId);
            if (actionCategory == null) return;

            var activities = await _activityRepository.GetByActionCategoryIdAsync(actionCategoryId);
            if (activities.Any(a => !string.Equals(a.Status, "Stopped", StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Cannot delete action category while activities have been run");
            }

            foreach (var activity in activities)
            {
                await _logRepository.DeleteByActivityIdAsync(activity.Id);
                await _reportRepository.DeleteByActivityIdAsync(activity.Id);
                await _activityRepository.DeleteAsync(activity.Id);
            }

            var actions = await _actionRepository.GetByActionCategoryIdAsync(actionCategoryId);
            foreach (var action in actions)
            {
                await _actionRepository.DeleteAsync(action.Id);
                var actionJson = SerializeActionSnapshot(action, deleted: true);
                var actionEnhanced = AddAction(actionJson, _localizer["ActionDeleted"]);
                _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, actionEnhanced);
            }

            await _actionCategoryRepository.DeleteAsync(actionCategoryId);

            var json = SerializeActionCategorySnapshot(actionCategory, deleted: true);
            var enhanced = AddAction(json, _localizer["ActionCategoryDeleted"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.ActionCategory, actionCategory.Id, enhanced);
        }

        public async Task<IEnumerable<ActionEntity>> ListActionsAsync(string actionCategoryId)
        {
            return await _actionRepository.GetByActionCategoryIdAsync(actionCategoryId);
        }

        public async Task<ActionEntity> CreateActionAsync(ActionEntity action)
        {
            var existing = await _actionRepository.GetByActionCategoryIdAsync(action.ActionCategoryId);
            if (existing.Any(s => string.Equals(s.Name, action.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action name must be unique per action category");
            }

            await _actionRepository.AddAsync(action);

            var json = SerializeActionSnapshot(action);
            var enhanced = AddAction(json, _localizer["ActionCreated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, enhanced);

            return action;
        }

        public async Task<ActionEntity> UpdateActionAsync(ActionEntity action)
        {
            var current = await _actionRepository.GetByIdAsync(action.Id);
            if (current == null) throw new EntityNotFoundApplicationException("Action not found");

            var existing = await _actionRepository.GetByActionCategoryIdAsync(action.ActionCategoryId);
            if (existing.Any(s => s.Id != action.Id && string.Equals(s.Name, action.Name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action name must be unique per action category");
            }

            await _actionRepository.UpdateAsync(action);

            var json = SerializeActionSnapshot(action);
            var enhanced = AddAction(json, _localizer["ActionUpdated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, enhanced);

            return action;
        }

        public async Task<ActionEntity> DuplicateActionAsync(string actionId, string newName)
        {
            var action = await _actionRepository.GetByIdAsync(actionId);
            if (action == null) throw new EntityNotFoundApplicationException("Action not found");

            var existing = await _actionRepository.GetByActionCategoryIdAsync(action.ActionCategoryId);
            if (existing.Any(s => string.Equals(s.Name, newName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ApplicationValidationException("Action name must be unique per action category");
            }

            var copy = ActionEntity.Create(
                actionCategoryId: action.ActionCategoryId,
                name: newName,
                builtInValue: false,
                objects: action.Objects,
                layouts: action.Layouts
            );
            await _actionRepository.AddAsync(copy);

            var json = SerializeActionSnapshot(copy);
            var enhanced = AddAction(json, _localizer["ActionDuplicated"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, copy.Id, enhanced);

            return copy;
        }

        public async Task DeleteActionAsync(string actionId)
        {
            var action = await _actionRepository.GetByIdAsync(actionId);
            if (action == null) return;
            if (action.BuiltIn)
            {
                throw new ApplicationValidationException("Cannot delete a builtIn action");
            }
            await _actionRepository.DeleteAsync(actionId);

            var json = SerializeActionSnapshot(action, deleted: true);
            var enhanced = AddAction(json, _localizer["ActionDeleted"]);
            _ = _chronicleClient.DraftAsync(DomainObjectsNames.Action, action.Id, enhanced);
        }

        public async Task<IEnumerable<ActionActivity>> ListActivitiesAsync(string actionCategoryId)
        {
            return await _activityRepository.GetByActionCategoryIdAsync(actionCategoryId);
        }

        public async Task<IEnumerable<ActionActivityLog>> ListLogsAsync(string activityId)
        {
            return await _logRepository.GetByActivityIdAsync(activityId);
        }

        public async Task<ActionActivity> CreateActivityAsync(string actionCategoryId, int targetCycleCount, string? setup)
        {
            var activity = ActionActivity.Create(actionCategoryId, targetCycleCount: targetCycleCount, setup: setup);
            
            // Outdate all other activities of the same action category
            var otherActivities = await _activityRepository.GetByActionCategoryIdAsync(actionCategoryId);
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
            if (setupRequirements.RequiresMml &&
                (string.IsNullOrEmpty(setupRequirements.ChatOptionId) ||
                 string.IsNullOrEmpty(setupRequirements.ProviderId) ||
                 string.IsNullOrEmpty(setupRequirements.ModelId)))
            {
                throw new ApplicationValidationException("Provider, Model, and Chat Option must be assigned before running the activity.");
            }

            var actionCategory = await _actionCategoryRepository.GetByIdAsync(activity.ActionCategoryId);
            if (actionCategory == null) throw new EntityNotFoundApplicationException("Action category not found");

            // Outdate all other activities of the same action category
            var otherActivities = await _activityRepository.GetByActionCategoryIdAsync(activity.ActionCategoryId);
            foreach (var other in otherActivities.Where(a => a.Id != activity.Id && !a.IsClosed))
            {
                await _actionRunner.StopAsync(other.Id);
                other.Outdate();
                await _activityRepository.UpdateAsync(other);
            }

            var concreteAction = ResolveConcreteAction(actionCategory);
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

            var actionCategory = await _actionCategoryRepository.GetByIdAsync(activity.ActionCategoryId);
            if (actionCategory == null) throw new EntityNotFoundApplicationException("Action category not found");

            var concreteAction = ResolveConcreteAction(actionCategory);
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
                ActionCategoryId = activity.ActionCategoryId,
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

        private IAction? ResolveConcreteAction(Domain.ActionCategory actionCategory)
        {
            var byName = _actions.FirstOrDefault(a => string.Equals(a.ActionType, actionCategory.Name, StringComparison.OrdinalIgnoreCase));
            if (byName != null) return byName;

            return _actions.Count() == 1 ? _actions.First() : null;
        }

        private static string SerializeActionCategorySnapshot(Domain.ActionCategory actionCategory, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = actionCategory.Id,
                ["name"] = actionCategory.Name,
                ["description"] = actionCategory.Description,
                ["builtIn"] = actionCategory.BuiltIn
            };
            if (deleted)
            {
                payload["deleted"] = true;
            }
            return System.Text.Json.JsonSerializer.Serialize(payload);
        }

        private static string SerializeActionSnapshot(ActionEntity action, bool deleted = false)
        {
            var payload = new Dictionary<string, object?>
            {
                ["id"] = action.Id,
                ["actionCategoryId"] = action.ActionCategoryId,
                ["name"] = action.Name,
                ["builtIn"] = action.BuiltIn,
                ["objects"] = action.Objects,
                ["layouts"] = action.Layouts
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

        private static (bool RequiresMml, string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ParseSetup(string? setupJson)
        {
            if (string.IsNullOrWhiteSpace(setupJson))
            {
                return (false, null, null, null, null);
            }

            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(setupJson);
                var root = doc.RootElement;
                var extracted = ExtractLegacyFields(root);
                if (HasAnyValue(extracted))
                {
                    return (true, extracted.ChatOptionId, extracted.ConversationProfileId, extracted.ProviderId, extracted.ModelId);
                }

                var mml = ExtractMmlFields(root);
                return (mml.RequiresMml, mml.ChatOptionId, mml.ConversationProfileId, mml.ProviderId, mml.ModelId);
            }
            catch
            {
                return (false, null, null, null, null);
            }
        }

        private static (string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ExtractLegacyFields(System.Text.Json.JsonElement root)
        {
            return (
                ReadString(root, "ChatOptionId"),
                ReadString(root, "ConversationProfileId"),
                ReadString(root, "ProviderId"),
                ReadString(root, "ModelId")
            );
        }

        private static (bool RequiresMml, string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) ExtractMmlFields(System.Text.Json.JsonElement root)
        {
            if (!TryGetProperty(root, "nodes", out var nodes) || nodes.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                if (!TryGetProperty(root, "objects", out nodes) || nodes.ValueKind != System.Text.Json.JsonValueKind.Array)
                {
                    return (false, null, null, null, null);
                }
            }

            bool requiresMml = false;
            string? chatOptionId = null;
            string? conversationProfileId = null;
            string? providerId = null;
            string? modelId = null;

            foreach (var item in nodes.EnumerateArray())
            {
                ExtractFromObject(item, ref requiresMml, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                if (requiresMml && HasAllRequired(chatOptionId, providerId, modelId))
                {
                    break;
                }
            }

            return (requiresMml, chatOptionId, conversationProfileId, providerId, modelId);
        }

        private static void ExtractFromObject(
            System.Text.Json.JsonElement element,
            ref bool requiresMml,
            ref string? chatOptionId,
            ref string? conversationProfileId,
            ref string? providerId,
            ref string? modelId)
        {
            if (TryGetProperty(element, "properties", out var properties) && properties.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                var functionality = ReadString(element, "functionality", "Functionality")?.Trim();
                if (string.Equals(functionality, "ai_agent", StringComparison.OrdinalIgnoreCase))
                {
                    if (TryGetProperty(properties, "aiAgent", out var aiAgent) && aiAgent.ValueKind == System.Text.Json.JsonValueKind.Object)
                    {
                        requiresMml = true;
                        if (TryGetProperty(aiAgent, "configuration", out var configuration) &&
                            configuration.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            if (TryGetProperty(configuration, "providerAndModel", out var providerAndModel) &&
                                providerAndModel.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                providerId ??= ReadString(providerAndModel, "ProviderId", "providerId");
                                modelId ??= ReadString(providerAndModel, "ModelId", "modelId");
                            }
                            if (TryGetProperty(configuration, "chatOption", out var chatOption) &&
                                chatOption.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                chatOptionId ??= ReadString(chatOption, "chatOptionId", "ChatOptionId");
                            }
                            if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                                conversationProfile.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                conversationProfileId ??= ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                            }
                        }
                    }
                }
                else if (TryGetProperty(properties, "mml", out var mml) && mml.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    var enabledValue = ReadBool(mml, "enabled");
                    if (enabledValue == true)
                    {
                        requiresMml = true;
                        if (TryGetProperty(mml, "configuration", out var configuration) &&
                            configuration.ValueKind == System.Text.Json.JsonValueKind.Object)
                        {
                            if (TryGetProperty(configuration, "providerAndModel", out var providerAndModel) &&
                                providerAndModel.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                providerId ??= ReadString(providerAndModel, "ProviderId", "providerId");
                                modelId ??= ReadString(providerAndModel, "ModelId", "modelId");
                            }
                            if (TryGetProperty(configuration, "chatOption", out var chatOption) &&
                                chatOption.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                chatOptionId ??= ReadString(chatOption, "chatOptionId", "ChatOptionId");
                            }
                            if (TryGetProperty(configuration, "conversationProfile", out var conversationProfile) &&
                                conversationProfile.ValueKind == System.Text.Json.JsonValueKind.Object)
                            {
                                conversationProfileId ??= ReadString(conversationProfile, "conversationProfileId", "ConversationProfileId");
                            }
                        }
                    }
                }
            }

            if (TryGetProperty(element, "nodes", out var nodes) && nodes.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var child in nodes.EnumerateArray())
                {
                    ExtractFromObject(child, ref requiresMml, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                    if (requiresMml && HasAllRequired(chatOptionId, providerId, modelId))
                    {
                        break;
                    }
                }
            }
            else if (TryGetProperty(element, "children", out var children) && children.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                foreach (var child in children.EnumerateArray())
                {
                    ExtractFromObject(child, ref requiresMml, ref chatOptionId, ref conversationProfileId, ref providerId, ref modelId);
                    if (requiresMml && HasAllRequired(chatOptionId, providerId, modelId))
                    {
                        break;
                    }
                }
            }
        }

        private static bool HasAnyValue((string? ChatOptionId, string? ConversationProfileId, string? ProviderId, string? ModelId) values)
        {
            return !string.IsNullOrEmpty(values.ChatOptionId) ||
                !string.IsNullOrEmpty(values.ConversationProfileId) ||
                !string.IsNullOrEmpty(values.ProviderId) ||
                !string.IsNullOrEmpty(values.ModelId);
        }

        private static bool HasAllRequired(string? chatOptionId, string? providerId, string? modelId)
        {
            return !string.IsNullOrEmpty(chatOptionId) &&
                !string.IsNullOrEmpty(providerId) &&
                !string.IsNullOrEmpty(modelId);
        }

        private static bool TryGetProperty(System.Text.Json.JsonElement element, string name, out System.Text.Json.JsonElement value)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
            value = default;
            return false;
        }

        private static string? ReadString(System.Text.Json.JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (TryGetProperty(element, name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
            return null;
        }

        private static bool? ReadBool(System.Text.Json.JsonElement element, params string[] names)
        {
            foreach (var name in names)
            {
                if (TryGetProperty(element, name, out var value) && value.ValueKind == System.Text.Json.JsonValueKind.True)
                {
                    return true;
                }
                if (TryGetProperty(element, name, out var falseValue) && falseValue.ValueKind == System.Text.Json.JsonValueKind.False)
                {
                    return false;
                }
            }
            return null;
        }
    }
}

