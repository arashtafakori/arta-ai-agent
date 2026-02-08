using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Http;
using System.Threading;
using System.Threading.Tasks;
using System;

namespace API.Seeders
{
    public class StartupSeeder : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public StartupSeeder(IServiceProvider services, IHttpContextAccessor httpContextAccessor)
        {
            _services = services;
            _httpContextAccessor = httpContextAccessor;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var scope = _services.CreateScope();
            
            // Mock HttpContext for CurrentUserService to work during startup seeding
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["ai_agent_profile"] = API.Clients.ProfileConstants.DefaultProfile;
            _httpContextAccessor.HttpContext = httpContext;

            var aiSeeder = scope.ServiceProvider.GetRequiredService<AiProviderSeeder>();
            var profileSeeder = scope.ServiceProvider.GetRequiredService<ConversationProfilesSeeder>();
            var chatSeeder = scope.ServiceProvider.GetRequiredService<ChatOptionsSeeder>();
            var actionCategorySeeder = scope.ServiceProvider.GetRequiredService<ActionCategorySeeder>();
            var apiEndpointServicesSeeder = scope.ServiceProvider.GetRequiredService<ApiEndpointServicesSeeder>();

            await aiSeeder.SeedAsync(API.Clients.ProfileConstants.DefaultProfile, stoppingToken);
            await profileSeeder.SeedAsync(API.Clients.ProfileConstants.DefaultProfile, stoppingToken);
            await chatSeeder.SeedAsync(API.Clients.ProfileConstants.DefaultProfile, stoppingToken);
            await actionCategorySeeder.SeedAsync(API.Clients.ProfileConstants.DefaultProfile, null, stoppingToken);
            await apiEndpointServicesSeeder.SeedAsync(API.Clients.ProfileConstants.DefaultProfile, stoppingToken);
        }
    }
}

