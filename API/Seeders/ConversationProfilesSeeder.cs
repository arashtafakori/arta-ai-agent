using Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace API.Seeders
{
    public class ConversationProfilesSeeder
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<ConversationProfilesSeeder> _logger;

        public ConversationProfilesSeeder(IServiceProvider services, ILogger<ConversationProfilesSeeder> logger)
        {
            _services = services;
            _logger = logger;
        }

        public async Task SeedAsync(string profileName, CancellationToken stoppingToken = default)
        {
            using var scope = _services.CreateScope();

            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE") ?? "InMemory";
            // Seed only when NOT using InMemory to avoid polluting transient in-memory DBs in tests
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var profileService = scope.ServiceProvider.GetRequiredService<ConversationProfileService>();
            var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

            var webRoot = environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
            }

            var assetsDir = Path.Combine(webRoot, "assets", "conversation-profiles");
            if (!Directory.Exists(assetsDir))
            {
                return;
            }

            // Do not seed when profiles already exist
            if (profileService.ListRaw().Any(a => string.Equals(a.Profile, profileName, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            var files = Directory.GetFiles(assetsDir, "*.json", SearchOption.TopDirectoryOnly);
            if (files.Length == 0)
            {
                return;
            }

            foreach (var file in files)
            {
                if (stoppingToken.IsCancellationRequested) break;

                try
                {
                    var raw = await File.ReadAllTextAsync(file, stoppingToken);

                    // Strip line comments starting with // (assumes comments are not inside string literals)
                    var jsonWithoutComments = StripLineComments(raw);

                    // Use System.Text.Json to parse and extract metadata fields
                    var node = JsonNode.Parse(jsonWithoutComments);
                    if (node is JsonObject root)
                    {
                        var name = root["name"]?.ToString();
                        
                        // Default to enabled if not present
                        bool enabled = true;
                        if (root["enabled"] != null &&
                            (root["enabled"]!.GetValueKind() == JsonValueKind.True ||
                             root["enabled"]!.GetValueKind() == JsonValueKind.False))
                        {
                            enabled = root["enabled"]!.GetValue<bool>();
                        }

                        var description = root["description"]?.ToString();

                        // If name is missing, generate one (matching CreateFromJson behavior)
                        if (string.IsNullOrWhiteSpace(name))
                        {
                            name = $"Profile {DateTime.UtcNow:yyyyMMdd-HHmmss}";
                        }

                        // Remove metadata fields from payload
                        root.Remove("name");
                        root.Remove("enabled");
                        root.Remove("description");
                        
                        // Also remove internal fields that should not be in payload
                        root.Remove("id");
                        root.Remove("userId");
                        root.Remove("updatedAt");

                        var payloadJson = root.ToJsonString(new JsonSerializerOptions { WriteIndented = false });

                        // Call the explicit Create method
                        profileService.Create("system", name!, enabled, description, payloadJson);
                    }
                }
                catch (Exception ex)
                {
                    // Log the error but don't break app startup due to invalid seed data
                    _logger.LogWarning(ex, "Failed to seed conversation profile from file {FileName}: {ErrorMessage}", file, ex.Message);
                }
            }

            await Task.CompletedTask;
        }

        private static string StripLineComments(string content)
        {
            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var idx = line.IndexOf("//", StringComparison.Ordinal);
                if (idx >= 0)
                {
                    line = line.Substring(0, idx);
                }
                lines[i] = line;
            }

            return string.Join(Environment.NewLine, lines);
        }
    }
}

