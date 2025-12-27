using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Domain;
using Application.Actions;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Actions
{
    public abstract class BaseAction : IAction
    {
        protected readonly IServiceProvider _serviceProvider;
        public abstract string ActionType { get; }

        protected BaseAction(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task RunAsync(ActionActivity activity, CancellationToken cancellationToken)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var actionRepo = scope.ServiceProvider.GetRequiredService<IActionRepository>();
                var activityRepo = scope.ServiceProvider.GetRequiredService<IActionActivityRepository>();
                var logRepo = scope.ServiceProvider.GetRequiredService<IActionActivityLogRepository>();
                
                var action = await actionRepo.GetByIdAsync(activity.ActionId);
                if (action == null) return;

                int cycleIndex = 0;
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (!action.IsInfinite && cycleIndex >= action.TargetCycleCount)
                        break;

                    bool success = false;
                    int attempts = 0;
                    while (attempts < action.MaxAttemptsPerCycle && !success && !cancellationToken.IsCancellationRequested)
                    {
                        attempts++;
                        try
                        {
                            success = await ExecuteCycleAsync(activity, cycleIndex, attempts, scope.ServiceProvider, cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            await LogAsync(logRepo, activity.Id, cycleIndex, null, new { status = "failed", attempt = attempts, error = ex.Message });
                        }
                    }

                    if (success)
                    {
                        if (!action.ContinueOnSuccess)
                            break;
                    }
                    else if (attempts >= action.MaxAttemptsPerCycle)
                    {
                        // Max attempts reached, stop action
                        break;
                    }

                    cycleIndex++;
                }

                activity.UpdateStatus("Completed");
                await activityRepo.UpdateAsync(activity);
            }
        }

        public virtual Task StopAsync(string activityId) => Task.CompletedTask;
        public virtual Task PauseAsync(string activityId) => Task.CompletedTask;

        protected abstract Task<bool> ExecuteCycleAsync(ActionActivity activity, int cycleIndex, int attemptNumber, IServiceProvider serviceProvider, CancellationToken cancellationToken);

        protected async Task LogAsync(IActionActivityLogRepository logRepo, string activityId, int cycleIndex, string? messageId, object logData)
        {
            var log = ActionActivityLog.Create(activityId, cycleIndex, messageId, JsonSerializer.Serialize(logData));
            await logRepo.AddAsync(log);
        }
    }
}

