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
            var setupRepository = scope.ServiceProvider.GetRequiredService<IActionSetupRepository>();
            
            if (items == null)
            {
                items = new List<ActionSeedItem>();
                var environment = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
                var webRoot = environment.WebRootPath;
                if (string.IsNullOrWhiteSpace(webRoot))
                {
                    webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
                }

                var assetsDir = Path.Combine(webRoot, "assets");
                var actionsDir = Path.Combine(assetsDir, "actions");

                if (Directory.Exists(actionsDir))
                {
                    var jsonFiles = Directory.GetFiles(actionsDir, "*.json");
                    foreach (var jsonFile in jsonFiles)
                    {
                        var json = await File.ReadAllTextAsync(jsonFile, stoppingToken);
                        var actionFile = JsonSerializer.Deserialize<ActionSeedItem>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        
                        if (actionFile != null)
                        {
                            items.Add(new ActionSeedItem
                            {
                                Name = actionFile.Name,
                                Description = actionFile.Description,
                                Protected = actionFile.Protected,
                                Setup = actionFile.Setup
                            });
                        }
                    }
                }
                else
                {
                    // Fallback to actions.json if the directory doesn't exist
                    var jsonPath = Path.Combine(assetsDir, "actions.json");
                    if (File.Exists(jsonPath))
                    {
                        var json = await File.ReadAllTextAsync(jsonPath, stoppingToken);
                        items = JsonSerializer.Deserialize<List<ActionSeedItem>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    }
                }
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
                        item.Description
                    );
                    await actionRepository.AddAsync(action);

                    var setup = ActionSetup.Create(
                        actionId: action.Id,
                        name: "Default",
                        protectedValue: item.Protected ?? true,
                        steps: item.Setup?.Steps != null ? JsonSerializer.Serialize(item.Setup.Steps) : null,
                        layouts: item.Setup?.Layouts
                    );
                    await setupRepository.AddAsync(setup);
                }
            }
        }

        public class ActionSeedItem
        {
            public string Name { get; set; } = default!;
            public string? Description { get; set; }
            public bool? Protected { get; set; }
            public ActionSetupSeed? Setup { get; set; }
        }

        public class ActionSetupSeed
        {
            public List<ActionStep>? Steps { get; set; }
            public string? Layouts { get; set; }
        }

        public class ActionStep
        {
            public string Id { get; set; } = default!;
            public string Type { get; set; } = "workflow";
            public string Name { get; set; } = default!;
            public string? Prompt { get; set; }
            public string? IfSucceeded { get; set; }
            public string? IfFailed { get; set; }
            public int MaxAttempts { get; set; }
            public object? Configuration { get; set; }
            public bool Starter { get; set; }
        }
    }
}

