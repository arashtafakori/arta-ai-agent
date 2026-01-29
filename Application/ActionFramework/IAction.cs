using System.Threading;
using System.Threading.Tasks;
using Artasoft.ActionFramework.Domain;

namespace Artasoft.ActionFramework.Application
{
    public interface IAction
    {
        string ActionType { get; }
        Task RunAsync(ActionActivity activity, CancellationToken cancellationToken);
        Task StopAsync(string activityId);
        Task PauseAsync(string activityId);
    }
}

