using System.Text.Json;

namespace ApiTests
{
    public static class JsonTestHelper
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }
} 