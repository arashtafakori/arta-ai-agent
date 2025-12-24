using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Background
{
    public class TemporaryChatCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<TemporaryChatCleanupService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1);

        public TemporaryChatCleanupService(IServiceProvider serviceProvider, ILogger<TemporaryChatCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Temporary Chat Cleanup Service is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    _logger.LogInformation("Running cleanup for temporary chat sessions...");
                    
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var chatSessionService = scope.ServiceProvider.GetRequiredService<ChatSessionService>();
                        chatSessionService.DeleteTemporarySessionsOlderThan24Hours();
                    }

                    _logger.LogInformation("Cleanup for temporary chat sessions completed.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while cleaning up temporary chat sessions.");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("Temporary Chat Cleanup Service is stopping.");
        }
    }
}

