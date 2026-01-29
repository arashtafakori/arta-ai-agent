using Artasoft.ActionFramework.Domain;
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Artasoft.ActionFramework.Application
{
    public class ActionRunner
    {
        private readonly ConcurrentDictionary<string, (CancellationTokenSource Cts, Task Task)> _runningActivities = new();

        public void Run(ActionActivity activity, IAction action)
        {
            var cts = new CancellationTokenSource();
            var task = Task.Run(async () =>
            {
                try
                {
                    await action.RunAsync(activity, cts.Token);
                }
                catch (OperationCanceledException)
                {
                    // Action stopped or paused
                }
                catch (Exception)
                {
                    // Log error if needed, but the action itself should handle its errors
                }
                finally
                {
                    _runningActivities.TryRemove(activity.Id, out _);
                }
            }, cts.Token);

            _runningActivities.TryAdd(activity.Id, (cts, task));
        }

        public async Task StopAsync(string activityId)
        {
            if (_runningActivities.TryRemove(activityId, out var pair))
            {
                pair.Cts.Cancel();
                try
                {
                    await pair.Task;
                }
                catch (OperationCanceledException) { }
            }
        }

        public void Pause(string activityId)
        {
            if (_runningActivities.TryGetValue(activityId, out var pair))
            {
                pair.Cts.Cancel();
            }
        }

        public void Resume(ActionActivity activity, IAction action)
        {
            Run(activity, action);
        }

        public bool IsRunning(string activityId)
        {
            return _runningActivities.ContainsKey(activityId);
        }
    }
}

