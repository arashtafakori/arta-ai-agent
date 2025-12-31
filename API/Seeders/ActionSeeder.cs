using Artasoft.ActionFramework.Application;
using Artasoft.ActionFramework.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace API.Seeders
{
    public class ActionSeeder
    {
        private readonly IServiceProvider _services;

        public ActionSeeder(IServiceProvider services)
        {
            _services = services;
        }

        public async Task SeedAsync(string profileName, List<ActionSeedItem>? items = null, CancellationToken stoppingToken = default)
        {
            using var scope = _services.CreateScope();
            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE") ?? "InMemory";
            // Seed only when NOT using InMemory to avoid polluting transient in-memory DBs in tests
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var actionRepository = scope.ServiceProvider.GetRequiredService<IActionRepository>();
            
            if (items == null)
            {
                var environment = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
                var webRoot = environment.WebRootPath;
                if (string.IsNullOrWhiteSpace(webRoot))
                {
                    webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
                }

                var assetsDir = Path.Combine(webRoot, "assets");
                var jsonPath = Path.Combine(assetsDir, "actions.json");

                if (!File.Exists(jsonPath))
                    return;

                var json = await File.ReadAllTextAsync(jsonPath, stoppingToken);
                items = JsonSerializer.Deserialize<List<ActionSeedItem>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            if (items == null || items.Count == 0)
            {
                return;
            }

            var existingActions = await actionRepository.GetAllAsync();
            
            foreach (var item in items)
            {
                var existing = existingActions.FirstOrDefault(a => 
                    string.Equals(a.Name, item.Name, StringComparison.OrdinalIgnoreCase));
                
                if (existing == null)
                {
                    var action = Artasoft.ActionFramework.Domain.Action.Create(
                        item.Name,
                        item.Description,
                        item.ActionType,
                        item.Steps != null ? JsonSerializer.Serialize(item.Steps) : null
                    );
                    await actionRepository.AddAsync(action);
                }
            }
        }

        public class ActionSeedItem
        {
            public string Name { get; set; } = default!;
            public string? Description { get; set; }
            public string ActionType { get; set; } = default!;
            public object? Steps { get; set; }
        }
    }
}

