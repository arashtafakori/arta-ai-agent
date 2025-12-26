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
    public class ChatOptionsSeeder
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<ChatOptionsSeeder> _logger;

        public ChatOptionsSeeder(IServiceProvider services, ILogger<ChatOptionsSeeder> logger)
        {
            _services = services;
            _logger = logger;
        }

        public async Task SeedAsync(string profileName, CancellationToken stoppingToken = default)
        {
            using var scope = _services.CreateScope();

            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE") ?? "InMemory";
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var chatOptionService = scope.ServiceProvider.GetRequiredService<ChatOptionService>();
            var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

            var webRoot = environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
            }

            var assetsDir = Path.Combine(webRoot, "assets", "chat-options");
            if (!Directory.Exists(assetsDir))
            {
                return;
            }

            if (chatOptionService.ListRaw().Any(a => string.Equals(a.Profile, profileName, StringComparison.OrdinalIgnoreCase)))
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
                    var jsonWithoutComments = StripLineComments(raw);
                    var node = JsonNode.Parse(jsonWithoutComments);
                    if (node is JsonObject root)
                    {
                        var name = root["name"]?.ToString();
                        
                        bool enabled = true;
                        if (root["enabled"] != null &&
                            (root["enabled"]!.GetValueKind() == JsonValueKind.True ||
                             root["enabled"]!.GetValueKind() == JsonValueKind.False))
                        {
                            enabled = root["enabled"]!.GetValue<bool>();
                        }

                        var description = root["description"]?.ToString();
                        
                        bool @protected = false;
                        if (root["protected"] != null &&
                            (root["protected"]!.GetValueKind() == JsonValueKind.True ||
                             root["protected"]!.GetValueKind() == JsonValueKind.False))
                        {
                            @protected = root["protected"]!.GetValue<bool>();
                        }

                        if (string.IsNullOrWhiteSpace(name))
                        {
                            name = $"ChatOption {DateTime.UtcNow:yyyyMMdd-HHmmss}";
                        }

                        root.Remove("name");
                        root.Remove("enabled");
                        root.Remove("description");
                        root.Remove("protected");
                        
                        root.Remove("id");
                        root.Remove("userId");
                        root.Remove("updatedAt");

                        var payloadJson = root.ToJsonString(new JsonSerializerOptions { WriteIndented = false });

                        chatOptionService.Create("system", name!, enabled, @protected, description, payloadJson);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to seed chat option from file {FileName}: {ErrorMessage}", file, ex.Message);
                }
            }
        }

        private static string StripLineComments(string content)
        {
            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var idx = line.IndexOf("//", StringComparison.Ordinal);
                if (idx >= 0) line = line.Substring(0, idx);
                lines[i] = line;
            }
            return string.Join(Environment.NewLine, lines);
        }
    }
}


