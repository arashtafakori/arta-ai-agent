using Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
            var tagService = scope.ServiceProvider.GetRequiredService<ConversationTagService>();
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

                    // Pre-seed tags listed in "// values:" comments
                    PreSeedTagsFromComments(raw, tagService);

                    // Strip line comments starting with // (assumes comments are not inside string literals)
                    var jsonWithoutComments = StripLineComments(raw);

                    // Use the same JSON contract as the public \"from-json\" endpoint
                    profileService.CreateFromNamesJson(jsonWithoutComments, userId: "system");
                }
                catch
                {
                    // Intentionally swallow exceptions to avoid breaking app startup due to seed data
                }
            }

            await Task.CompletedTask;
        }

        private static void PreSeedTagsFromComments(string content, ConversationTagService tagService)
        {
            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            var pathStack = new Stack<string>();

            foreach (var originalLine in lines)
            {
                var line = originalLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                // Track object path: lines like  \"identity\": {  or  \"codeStyle\": {
                if (line.StartsWith("\"") && line.Contains("{"))
                {
                    var nameEnd = line.IndexOf('"', 1);
                    if (nameEnd > 1)
                    {
                        var name = line.Substring(1, nameEnd - 1);
                        pathStack.Push(name);
                    }
                }

                if (line.StartsWith("}"))
                {
                    if (pathStack.Count > 0)
                    {
                        pathStack.Pop();
                    }
                }

                var valuesIndex = line.IndexOf("// values:", StringComparison.Ordinal);
                if (valuesIndex >= 0)
                {
                    // Try to extract property name to build TagType
                    var propName = ExtractPropertyName(line);
                    if (string.IsNullOrEmpty(propName)) continue;

                    var tagTypeParts = pathStack.Reverse().Concat(new[] { propName }).ToArray();
                    var tagType = string.Join(".", tagTypeParts);

                    var valuesPart = line.Substring(valuesIndex + "// values:".Length).Trim();
                    var values = ParseValuesList(valuesPart);
                    foreach (var v in values)
                    {
                        if (!string.IsNullOrWhiteSpace(v))
                        {
                            try
                            {
                                tagService.EnsureTagId("ConversationProfile", tagType, v.Trim());
                            }
                            catch
                            {
                                // Ignore individual tag errors during seeding
                            }
                        }
                    }
                }
            }
        }

        private static string ExtractPropertyName(string line)
        {
            // Handles patterns like:  \"roles\": [ ... ]
            var quoteStart = line.IndexOf('"');
            if (quoteStart < 0) return string.Empty;
            var quoteEnd = line.IndexOf('"', quoteStart + 1);
            if (quoteEnd <= quoteStart) return string.Empty;
            return line.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
        }

        private static IEnumerable<string> ParseValuesList(string valuesPart)
        {
            // valuesPart examples:
            //  \"professional\", \"student\"
            //  \"general\", \"medical\", \"education\", \"software\"
            var results = new List<string>();
            var sb = new StringBuilder();
            bool inQuote = false;

            foreach (var ch in valuesPart)
            {
                if (ch == '"')
                {
                    if (inQuote)
                    {
                        // end of value
                        results.Add(sb.ToString());
                        sb.Clear();
                        inQuote = false;
                    }
                    else
                    {
                        inQuote = true;
                    }
                }
                else if (inQuote)
                {
                    sb.Append(ch);
                }
            }

            return results;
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


