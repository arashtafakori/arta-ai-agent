using Application;
using Application.AiConfigurations;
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
    public class AiProviderSeeder
    {
        private readonly IServiceProvider _services;

        public AiProviderSeeder(IServiceProvider services)
        {
            _services = services;
        }

        public async Task SeedAsync(string profileName, CancellationToken stoppingToken = default)
        {
            using var scope = _services.CreateScope();
            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE") ?? "InMemory";
            // Seed only when NOT using InMemory to avoid polluting transient in-memory DBs in tests
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var provider = scope.ServiceProvider.GetRequiredService<AiProviderService>();
            var environment = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();

            var webRoot = environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
            }

            var assetsDir = Path.Combine(webRoot, "assets");
            var jsonPath = Path.Combine(assetsDir, "ai-providers.json");

            if (!File.Exists(jsonPath))
                return;

            var json = await File.ReadAllTextAsync(jsonPath, stoppingToken);
            var items = JsonSerializer.Deserialize<List<AiProviderSeedItem>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<AiProviderSeedItem>();

            if (items.Count == 0)
            {
                return;
            }
            
            if (provider.List().Any(a => string.Equals(a.Profile, profileName, StringComparison.OrdinalIgnoreCase)))
                return;

            foreach (var item in items)
            {
                var existing = provider.List().FirstOrDefault(a => string.Equals(a.Name, item.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(a.Profile, profileName, StringComparison.OrdinalIgnoreCase));
                if (existing == null)
                {
                    try
                    {
                        provider.Create(item.Provider, item.Name, item.Configuration, item.IsEnabled, item.Order);
                    }
                    catch (Exception e)
                    {
                        var dd = e;
                    }
                }
            }

            await Task.CompletedTask;
        }

        private class AiProviderSeedItem
        {
            public string Provider { get; set; } = default!;
            public string Name { get; set; } = default!;
            public AiProviderConfiguration? Configuration { get; set; }
            public bool IsEnabled { get; set; }
            public int Order { get; set; }
        }
    }
}
