using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Artasoft.ActionFramework.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace Artasoft.ActionFramework.Application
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

                try
                {
                    await ExecuteAsync(activity, action, scope.ServiceProvider, cancellationToken);
                }
                catch (Exception ex)
                {
                    await LogAsync(logRepo, activity.Id, new { status = "failed", error = ex.Message });
                }

                activity.UpdateStatus("Completed");
                await activityRepo.UpdateAsync(activity);
            }
        }

        public virtual Task StopAsync(string activityId) => Task.CompletedTask;
        public virtual Task PauseAsync(string activityId) => Task.CompletedTask;

        protected abstract Task ExecuteAsync(ActionActivity activity, Artasoft.ActionFramework.Domain.Action action, IServiceProvider serviceProvider, CancellationToken cancellationToken);

        protected async Task LogAsync(IActionActivityLogRepository logRepo, string activityId, object logData)
        {
            var log = ActionActivityLog.Create(activityId, JsonSerializer.Serialize(logData));
            await logRepo.AddAsync(log);
        }
    }
}

