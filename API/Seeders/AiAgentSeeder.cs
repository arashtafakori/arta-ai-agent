using Application;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace API.Seeders
{
    public class AiAgentSeeder : BackgroundService
    {
        private readonly IServiceProvider _services;

        public AiAgentSeeder(IServiceProvider services)
        {
            _services = services;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var scope = _services.CreateScope();
            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE") ?? "InMemory";
            // Seed only when NOT using InMemory to avoid polluting transient in-memory DBs in tests
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var service = scope.ServiceProvider.GetRequiredService<AiAgentService>();
            var environment = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();

            var webRoot = environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
            }

            var assetsDir = Path.Combine(webRoot, "assets");
            var jsonPath = Path.Combine(assetsDir, "ai-agents.json");

            if (!File.Exists(jsonPath))
            {
                return;
            }

            var json = await File.ReadAllTextAsync(jsonPath, stoppingToken);
            var items = JsonSerializer.Deserialize<List<AiAgentSeedItem>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<AiAgentSeedItem>();

            if (items.Count == 0)
            {
                return;
            }

            // Idempotent: check by name before create
            foreach (var item in items)
            {
                var existing = service.List().FirstOrDefault(a => string.Equals(a.Name, item.Name, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    try
                    {
                        // Serialize the configuration object to JSON string
                        string? configurationJson = null;
                        if (item.Configuration != null)
                        {
                            configurationJson = JsonSerializer.Serialize(item.Configuration);
                        }
                        
                        service.Create(item.Type, item.Name, configurationJson, item.IsEnabled);
                    }
                    catch (Exception e)
                    {
                        var dd = e;
                    }
                }
            }

            await Task.CompletedTask;
        }

        private class AiAgentSeedItem
        {
            public string Type { get; set; } = default!;
            public string Name { get; set; } = default!;
            public JsonElement? Configuration { get; set; }
            public bool IsEnabled { get; set; }
        }
    }
}
