using System.Threading;
using System.Threading.Tasks;
using Domain;

namespace Application.Actions
{
    public interface IAction
    {
        string ActionType { get; }
        Task RunAsync(ActionActivity activity, CancellationToken cancellationToken);
        Task StopAsync(string activityId);
        Task PauseAsync(string activityId);
    }
}

