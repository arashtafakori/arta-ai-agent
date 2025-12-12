using Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace API.Seeders
{
    public class ConversationProfilesSeeder : BackgroundService
    {
        private readonly IServiceProvider _services;

        public ConversationProfilesSeeder(IServiceProvider services)
        {
            _services = services;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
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
            if (profileService.ListRaw().Any())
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

                    // Use the same JSON contract as the public \"from-json\" endpoint
                    profileService.CreateFromJson(jsonWithoutComments, userId: "system");
                }
                catch
                {
                    // Intentionally swallow exceptions to avoid breaking app startup due to seed data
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
