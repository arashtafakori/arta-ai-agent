using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TestPreviewLogic
{
    class Program
    {
        static void Main(string[] args)
        {
            // Test the FilterMetaFields logic
            var json = @"{
                ""id"": ""test-id"",
                ""name"": ""Test Profile"",
                ""description"": ""Test Description"",
                ""enabled"": true,
                ""userId"": ""user-1"",
                ""updatedAt"": ""2024-01-01T00:00:00Z"",
                ""general"": {
                    ""name"": ""Test"",
                    ""age"": 30,
                    ""directness_options"": [""low"", ""medium"", ""high""],
                    ""directness_help"": ""How direct should the AI be?""
                },
                ""identity"": {
                    ""displayName"": ""User"",
                    ""roles_options"": [""professional"", ""student""],
                    ""roles_help"": ""Select roles""
                },
                ""settings_options"": [""option1"", ""option2""],
                ""settings_help"": ""Settings help text""
            }";

            var root = JsonNode.Parse(json) as JsonObject;
            
            // Simulate the GetPreviewData logic
            var preview = new JsonObject();
            
            // Add metadata fields
            preview["id"] = root?["id"]?.DeepClone();
            preview["name"] = root?["name"]?.DeepClone();
            preview["description"] = root?["description"]?.DeepClone();
            preview["enabled"] = root?["enabled"]?.DeepClone();
            preview["userId"] = root?["userId"]?.DeepClone();
            preview["updatedAt"] = root?["updatedAt"]?.DeepClone();
            
            // Copy all fields from payload, excluding those ending with "_options" or "_help"
            foreach (var kv in root!)
            {
                if (kv.Key.EndsWith("_options", StringComparison.OrdinalIgnoreCase) || 
                    kv.Key.EndsWith("_help", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Recursively filter nested objects
                preview[kv.Key] = FilterMetaFields(kv.Value);
            }
            
            Console.WriteLine("Original JSON:");
            Console.WriteLine(JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("\nPreview JSON (filtered):");
            Console.WriteLine(JsonSerializer.Serialize(preview, new JsonSerializerOptions { WriteIndented = true }));
            
            // Verify that _options and _help fields are removed
            bool hasOptionsOrHelp = false;
            CheckForOptionsOrHelp(preview, ref hasOptionsOrHelp);
            Console.WriteLine($"\nContains _options or _help fields: {hasOptionsOrHelp}");
        }
        
        static JsonNode? FilterMetaFields(JsonNode? node)
        {
            if (node is JsonObject obj)
            {
                var filtered = new JsonObject();
                foreach (var kv in obj)
                {
                    if (kv.Key.EndsWith("_options", StringComparison.OrdinalIgnoreCase) || 
                        kv.Key.EndsWith("_help", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    filtered[kv.Key] = FilterMetaFields(kv.Value);
                }
                return filtered;
            }
            else if (node is JsonArray array)
            {
                var filteredArray = new JsonArray();
                foreach (var item in array)
                {
                    filteredArray.Add(FilterMetaFields(item));
                }
                return filteredArray;
            }
            else
            {
                return node?.DeepClone();
            }
        }
        
        static void CheckForOptionsOrHelp(JsonNode? node, ref bool found)
        {
            if (found) return;
            
            if (node is JsonObject obj)
            {
                foreach (var kv in obj)
                {
                    if (kv.Key.EndsWith("_options", StringComparison.OrdinalIgnoreCase) || 
                        kv.Key.EndsWith("_help", StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        return;
                    }
                    CheckForOptionsOrHelp(kv.Value, ref found);
                }
            }
            else if (node is JsonArray array)
            {
                foreach (var item in array)
                {
                    CheckForOptionsOrHelp(item, ref found);
                }
            }
        }
    }
}
