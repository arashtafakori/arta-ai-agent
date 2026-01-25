using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Actions;
using Domain;
using Artasoft.Utils.Application;
using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;

namespace Application.Actions
{
    public class ActionService
    {
        private readonly IActionRepository _actionRepository;
        private readonly IActionActivityRepository _activityRepository;
        private readonly IActionActivityLogRepository _logRepository;
        private readonly IActionActivityReportRepository _reportRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IEnumerable<IAction> _actions;
        private readonly ActionRunner _actionRunner;

        public ActionService(
            IActionRepository actionRepository,
            IActionActivityRepository activityRepository,
            IActionActivityLogRepository logRepository,
            IActionActivityReportRepository reportRepository,
            ICurrentUserService currentUser,
            IEnumerable<IAction> actions,
            ActionRunner actionRunner)
        {
            _actionRepository = actionRepository;
            _activityRepository = activityRepository;
            _logRepository = logRepository;
            _reportRepository = reportRepository;
            _currentUser = currentUser;
            _actions = actions;
            _actionRunner = actionRunner;
        }

        public async Task<IEnumerable<Artasoft.ActionFramework.Domain.Action>> ListActionsAsync()
        {
            return await _actionRepository.GetAllAsync();
        }

        public async Task UpdateStepsLayoutsAsync(string actionId, string? stepsLayouts)
        {
            var action = await _actionRepository.GetByIdAsync(actionId);
            if (action == null) throw new EntityNotFoundApplicationException("Action not found");

            action.UpdateStepsLayouts(stepsLayouts);
            await _actionRepository.UpdateAsync(action);
        }

        public async Task<IEnumerable<ActionActivity>> ListActivitiesAsync(string actionId)
        {
            return await _activityRepository.GetByActionIdAsync(actionId);
        }

        public async Task<IEnumerable<ActionActivityLog>> ListLogsAsync(string activityId)
        {
            return await _logRepository.GetByActivityIdAsync(activityId);
        }

        public async Task<ActionActivity> CreateActivityAsync(string actionId, int targetCycleCount, string? configuration)
        {
            var activity = ActionActivity.Create(actionId, targetCycleCount: targetCycleCount, configuration: configuration);
            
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

        public async Task UpdateActivityPreferencesAsync(
            string activityId, 
            string? chatOptionId, 
            string? conversationProfileId, 
            string? providerId, 
            string? modelId,
            string? cachedPreferences = null)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            activity.UpdatePreferences(chatOptionId, conversationProfileId, providerId, modelId, cachedPreferences);
            await _activityRepository.UpdateAsync(activity);
        }

        public async Task RunActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            if (activity.IsClosed) throw new ApplicationValidationException("Cannot run a closed activity");

            if (string.IsNullOrEmpty(activity.ChatOptionId) || 
                string.IsNullOrEmpty(activity.ProviderId) || 
                string.IsNullOrEmpty(activity.ModelId))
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

            var concreteAction = _actions.FirstOrDefault(a => a.ActionType == action.ActionType);
            if (concreteAction == null) throw new ApplicationValidationException($"Action implementation for {action.ActionType} not found");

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

            var concreteAction = _actions.FirstOrDefault(a => a.ActionType == action.ActionType);
            if (concreteAction == null) throw new ApplicationValidationException($"Action implementation for {action.ActionType} not found");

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
    }
}

