using System;
using Xunit;

namespace ApiTests
{
    public class RepositoryTypeFixture : IDisposable
    {
        public RepositoryTypeFixture()
        {
            Environment.SetEnvironmentVariable("REPOSITORY_TYPE", "InMemory");
            // Use a unique SQLite db file per test run to avoid cross-test contamination
            var sqliteDb = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ai-agent-provider-tests-" + Guid.NewGuid().ToString("N") + ".db");
            Environment.SetEnvironmentVariable("SQLITE_CONNECTION_STRING", $"Data Source={sqliteDb}");
            Environment.SetEnvironmentVariable("DISABLE_AUTH", "true");
            Environment.SetEnvironmentVariable("DISABLE_CHRONICLE", "true");
            Environment.SetEnvironmentVariable("DISABLE_SEEDERS", "true");
            Environment.SetEnvironmentVariable("DISABLE_MEDIA", "true");
        }

        public void Dispose()
        {
        }
    }
}

