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
        private readonly IChatSessionRepository _chatSessionRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IEnumerable<IAction> _actions;
        private readonly ActionRunner _actionRunner;

        public ActionService(
            IActionRepository actionRepository,
            IActionActivityRepository activityRepository,
            IActionActivityLogRepository logRepository,
            IChatSessionRepository chatSessionRepository,
            ICurrentUserService currentUser,
            IEnumerable<IAction> actions,
            ActionRunner actionRunner)
        {
            _actionRepository = actionRepository;
            _activityRepository = activityRepository;
            _logRepository = logRepository;
            _chatSessionRepository = chatSessionRepository;
            _currentUser = currentUser;
            _actions = actions;
            _actionRunner = actionRunner;
        }

        public async Task<IEnumerable<Artasoft.ActionFramework.Domain.Action>> ListActionsAsync()
        {
            return await _actionRepository.GetAllAsync();
        }

        public async Task<IEnumerable<ActionActivity>> ListActivitiesAsync(string actionId)
        {
            return await _activityRepository.GetByActionIdAsync(actionId);
        }

        public async Task<IEnumerable<ActionActivityLog>> ListLogsAsync(string activityId)
        {
            return await _logRepository.GetByActivityIdAsync(activityId);
        }

        public async Task<ActionActivity> StartActivityAsync(string actionId, string? executionPlan, string profile, string aiProviderId, string modelId)
        {
            var action = await _actionRepository.GetByIdAsync(actionId);
            if (action == null) throw new EntityNotFoundApplicationException("Action not found");

            var userId = _currentUser.UserId;
            if (string.IsNullOrEmpty(userId)) throw new ApplicationValidationException("User ID is required");

            // Create a chat session for this action
            var chatSession = ChatSession.Create(profile, userId, $"Action: {action.Title}", isTemporaryChat: false, isActionSession: true);
            _chatSessionRepository.Add(chatSession);

            var activity = ActionActivity.Create(actionId, chatSession.Id, executionPlan);
            await _activityRepository.AddAsync(activity);

            var concreteAction = _actions.FirstOrDefault(a => a.ActionType == action.ActionType);
            if (concreteAction == null) throw new ApplicationValidationException($"Action implementation for {action.ActionType} not found");

            _actionRunner.Run(activity, concreteAction);

            return activity;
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

        public async Task<ActionActivityReport> GetReportAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            var logs = await _logRepository.GetByActivityIdAsync(activityId);
            var action = await _actionRepository.GetByIdAsync(activity.ActionId);

            var report = new ActionActivityReport
            {
                Id = Guid.NewGuid().ToString(),
                ActionId = activity.ActionId,
                ActionActivityId = activity.Id,
                Summary = new ActionReportSummary
                {
                    Total = action?.TargetCycleCount ?? 0,
                    // These should be calculated based on logs
                    Passed = logs.Count(l => l.Log?.Contains("\"status\":\"succeeded\"") == true),
                    Failed = logs.Count(l => l.Log?.Contains("\"status\":\"failed\"") == true),
                },
                Cycles = logs.Select(l => new CycleReportItem
                {
                    CycleIndex = l.CycleIndex,
                    // AttemptNumber and Status would need more complex parsing of the Log JSON
                    Status = l.Log?.Contains("\"status\":\"succeeded\"") == true ? "succeeded" : "failed"
                }).ToList()
            };
            
            report.Summary.Remained = report.Summary.Total - (report.Summary.Passed + report.Summary.Failed);
            
            return report;
        }

        public async Task DeleteActivityAsync(string activityId)
        {
            var activity = await _activityRepository.GetByIdAsync(activityId);
            if (activity == null) throw new EntityNotFoundApplicationException("Activity not found");

            // Check if activity is running or paused
            if (activity.Status == "Running" || activity.Status == "Paused")
            {
                throw new ApplicationValidationException("Cannot delete a running or paused activity");
            }

            // Use reflection to call DeleteByActivityIdAsync method on log repository
            var logRepoType = _logRepository.GetType();
            var deleteLogsMethod = logRepoType.GetMethod("DeleteByActivityIdAsync");
            if (deleteLogsMethod != null)
            {
                var task = (Task)deleteLogsMethod.Invoke(_logRepository, new object[] { activityId })!;
                await task;
            }
            else
            {
                throw new InvalidOperationException("Log repository does not support delete operation");
            }
            
            // Use reflection to call DeleteAsync method on activity repository
            var activityRepoType = _activityRepository.GetType();
            var deleteActivityMethod = activityRepoType.GetMethod("DeleteAsync");
            if (deleteActivityMethod != null)
            {
                var task = (Task)deleteActivityMethod.Invoke(_activityRepository, new object[] { activityId })!;
                await task;
            }
            else
            {
                throw new InvalidOperationException("Activity repository does not support delete operation");
            }
        }
    }
}

