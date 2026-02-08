using Application.Actions;
using Domain;
using ActionEntity = Domain.Action;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace API.Seeders
{
    public class ApiEndpointServicesSeeder
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<ApiEndpointServicesSeeder> _logger;

        public ApiEndpointServicesSeeder(IServiceProvider services, ILogger<ApiEndpointServicesSeeder> logger)
        {
            _services = services;
            _logger = logger;
        }

        public async Task SeedAsync(string profileName, CancellationToken stoppingToken = default)
        {
            using var scope = _services.CreateScope();

            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE");
            // Seed only when NOT using InMemory to avoid polluting transient in-memory DBs in tests
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

            var webRoot = environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
            }

            var assetsDir = Path.Combine(webRoot, "assets", "api-endpoint-services");
            if (!Directory.Exists(assetsDir))
            {
                return;
            }

            var files = Directory.GetFiles(assetsDir, "*.json", SearchOption.TopDirectoryOnly);
            if (files.Length == 0)
            {
                return;
            }

            var actionCategoryRepository = scope.ServiceProvider.GetRequiredService<IActionCategoryRepository>();
            var actionRepository = scope.ServiceProvider.GetRequiredService<IActionRepository>();
            var apiServiceRepository = scope.ServiceProvider.GetRequiredService<IApiServiceRepository>();
            var apiEndpointRepository = scope.ServiceProvider.GetRequiredService<IApiEndpointRepository>();

            var actionCategories = (await actionCategoryRepository.GetAllAsync()).ToList();
            if (actionCategories.Count == 0)
            {
                return;
            }

            var actions = new List<ActionEntity>();
            foreach (var actionCategory in actionCategories)
            {
                var actionCategoryActions = await actionRepository.GetByActionCategoryIdAsync(actionCategory.Id);
                actions.AddRange(actionCategoryActions);
            }

            var builtInActions = actions.Where(s => s.BuiltIn).ToList();
            if (builtInActions.Count == 0)
            {
                return;
            }

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            foreach (var action in builtInActions)
            {
                if (stoppingToken.IsCancellationRequested) break;

                var existingServices = (await apiServiceRepository.GetByActionIdAsync(action.Id)).ToList();

                foreach (var file in files)
                {
                    if (stoppingToken.IsCancellationRequested) break;

                    ApiServiceSeedItem? seed;
                    try
                    {
                        var json = await File.ReadAllTextAsync(file, stoppingToken);
                        seed = JsonSerializer.Deserialize<ApiServiceSeedItem>(json, options);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to read api service seed file {FileName}: {ErrorMessage}", file, ex.Message);
                        continue;
                    }

                    if (seed == null || string.IsNullOrWhiteSpace(seed.Name) || string.IsNullOrWhiteSpace(seed.BaseUrl))
                    {
                        continue;
                    }

                    var service = existingServices.FirstOrDefault(s =>
                        string.Equals(s.Name, seed.Name, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(s.BaseUrl, seed.BaseUrl, StringComparison.OrdinalIgnoreCase));

                    if (service == null)
                    {
                        service = ApiService.Create(action.Id, seed.Name, seed.Description, seed.BaseUrl);
                        await apiServiceRepository.AddAsync(service);
                        existingServices.Add(service);
                    }

                    if (seed.ApiEndpoints == null || seed.ApiEndpoints.Count == 0)
                    {
                        continue;
                    }

                    var existingEndpoints = (await apiEndpointRepository.GetByApiServiceIdAsync(service.Id)).ToList();

                    foreach (var endpointSeed in seed.ApiEndpoints)
                    {
                        if (string.IsNullOrWhiteSpace(endpointSeed.Name) || string.IsNullOrWhiteSpace(endpointSeed.Type))
                        {
                            continue;
                        }

                        if (existingEndpoints.Any(e => string.Equals(e.Name, endpointSeed.Name, StringComparison.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        var definitionJson = NormalizeDefinition(endpointSeed.Definition);

                        var endpoint = ApiEndpoint.Create(
                            service.Id,
                            endpointSeed.Name,
                            endpointSeed.Description,
                            endpointSeed.Type,
                            definitionJson);

                        await apiEndpointRepository.AddAsync(endpoint);
                        existingEndpoints.Add(endpoint);
                    }
                }
            }
        }

        private static string? NormalizeDefinition(JsonElement? definition)
        {
            if (!definition.HasValue)
            {
                return null;
            }

            var value = definition.Value;
            if (value.ValueKind == JsonValueKind.Null || value.ValueKind == JsonValueKind.Undefined)
            {
                return null;
            }

            return value.GetRawText();
        }

        private class ApiServiceSeedItem
        {
            public string Name { get; set; } = default!;
            public string BaseUrl { get; set; } = default!;
            public string? Description { get; set; }

            [JsonPropertyName("api-endpoints")]
            public List<ApiEndpointSeedItem>? ApiEndpoints { get; set; }
        }

        private class ApiEndpointSeedItem
        {
            public string Name { get; set; } = default!;
            public string? Description { get; set; }
            public string Type { get; set; } = default!;
            public JsonElement? Definition { get; set; }
        }
    }
}

