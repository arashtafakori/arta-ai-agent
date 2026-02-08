using Domain;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Application.Actions
{
    public interface IActionCategoryRepository
    {
        Task<Domain.ActionCategory?> GetByIdAsync(string id);
        Task<IEnumerable<Domain.ActionCategory>> GetAllAsync();
        Task AddAsync(Domain.ActionCategory actionCategory);
        Task UpdateAsync(Domain.ActionCategory actionCategory);
        Task DeleteAsync(string id);
    }

    public interface IActionSetupRepository
    {
        Task<ActionSetup?> GetByIdAsync(string id);
        Task<IEnumerable<ActionSetup>> GetByActionCategoryIdAsync(string actionCategoryId);
        Task AddAsync(ActionSetup setup);
        Task UpdateAsync(ActionSetup setup);
        Task DeleteAsync(string id);
    }

    public interface IActionActivityRepository
    {
        Task<ActionActivity?> GetByIdAsync(string id);
        Task<IEnumerable<ActionActivity>> GetByActionCategoryIdAsync(string actionCategoryId);
        Task<IEnumerable<ActionActivity>> GetByChatOptionIdAsync(string chatOptionId);
        Task<IEnumerable<ActionActivity>> GetByConversationProfileIdAsync(string conversationProfileId);
        Task AddAsync(ActionActivity activity);
        Task UpdateAsync(ActionActivity activity);
        Task DeleteAsync(string id);
    }

    public interface IActionActivityLogRepository
    {
        Task<IEnumerable<ActionActivityLog>> GetByActivityIdAsync(string activityId);
        Task AddAsync(ActionActivityLog log);
        Task DeleteByActivityIdAsync(string activityId);
    }

    public interface IActionActivityReportRepository
    {
        Task<ActionActivityReport?> GetByActivityIdAsync(string activityId);
        Task AddAsync(ActionActivityReport report);
        Task UpdateAsync(ActionActivityReport report);
        Task DeleteByActivityIdAsync(string activityId);
    }

    public interface IApiServiceRepository
    {
        Task<ApiService?> GetByIdAsync(string id);
        Task<IEnumerable<ApiService>> GetByActionSetupIdAsync(string actionSetupId);
        Task AddAsync(ApiService service);
        Task UpdateAsync(ApiService service);
        Task DeleteAsync(string id);
    }

    public interface IApiEndpointRepository
    {
        Task<ApiEndpoint?> GetByIdAsync(string id);
        Task<IEnumerable<ApiEndpoint>> GetByApiServiceIdAsync(string apiServiceId);
        Task AddAsync(ApiEndpoint endpoint);
        Task UpdateAsync(ApiEndpoint endpoint);
        Task DeleteAsync(string id);
    }
}

