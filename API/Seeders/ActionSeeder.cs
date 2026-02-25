using Application.Actions;
using Domain;
using ActionEntity = Domain.Action;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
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

        public async Task SeedAsync(string profileName, List<ActionCategorySeedItem>? items = null, CancellationToken stoppingToken = default)
        {
            using var scope = _services.CreateScope();
            var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE");
            // Seed only when NOT using InMemory to avoid polluting transient in-memory DBs in tests
            if (string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase)) return;

            var actionCategoryRepository = scope.ServiceProvider.GetRequiredService<IActionCategoryRepository>();
            var actionRepository = scope.ServiceProvider.GetRequiredService<IActionRepository>();
            
            if (items == null)
            {
                items = new List<ActionCategorySeedItem>();
                var environment = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
                var webRoot = environment.WebRootPath;
                if (string.IsNullOrWhiteSpace(webRoot))
                {
                    webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
                }

                var assetsDir = Path.Combine(webRoot, "assets");
                var actionCategoriesDir = Path.Combine(assetsDir, "action_categories");
                var actionsDir = Path.Combine(assetsDir, "actions");

                if (Directory.Exists(actionCategoriesDir) || Directory.Exists(actionsDir))
                {
                    var jsonFiles = new List<string>();
                    if (Directory.Exists(actionCategoriesDir))
                    {
                        jsonFiles.AddRange(Directory.GetFiles(actionCategoriesDir, "*.json"));
                    }
                    if (Directory.Exists(actionsDir))
                    {
                        jsonFiles.AddRange(Directory.GetFiles(actionsDir, "*.json"));
                    }
                    foreach (var jsonFile in jsonFiles.Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        var json = await File.ReadAllTextAsync(jsonFile, stoppingToken);
                        var actionCategoryFile = JsonSerializer.Deserialize<ActionCategorySeedItem>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        
                        if (actionCategoryFile != null)
                        {
                            items.Add(new ActionCategorySeedItem
                            {
                                Name = actionCategoryFile.ActionCategory?.Name ?? actionCategoryFile.Name,
                                Description = actionCategoryFile.ActionCategory?.Description ?? actionCategoryFile.Description,
                                BuiltIn = actionCategoryFile.ActionCategory?.BuiltIn ?? actionCategoryFile.BuiltIn,
                                Objects = actionCategoryFile.Actions ?? actionCategoryFile.Objects,
                                Setup = actionCategoryFile.Setup
                            });
                        }
                    }
                }
                else
                {
                    // Fallback to action_categories.json if the directory doesn't exist
                    var jsonPath = Path.Combine(assetsDir, "action_categories.json");
                    if (!File.Exists(jsonPath))
                    {
                        // Try legacy actions.json
                        jsonPath = Path.Combine(assetsDir, "actions.json");
                    }
                    if (File.Exists(jsonPath))
                    {
                        var json = await File.ReadAllTextAsync(jsonPath, stoppingToken);
                        items = JsonSerializer.Deserialize<List<ActionCategorySeedItem>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    }
                }
            }

            if (items == null || items.Count == 0)
            {
                return;
            }

            var existingActionCategories = (await actionCategoryRepository.GetAllAsync()).ToList();
            
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Name))
                {
                    continue;
                }

                var actionCategory = existingActionCategories.FirstOrDefault(a => 
                    string.Equals(a.Name, item.Name, StringComparison.OrdinalIgnoreCase));
                
                if (actionCategory == null)
                {
                    actionCategory = Domain.ActionCategory.Create(
                        item.Name,
                        item.Description,
                        builtIn: item.BuiltIn ?? false
                    );
                    await actionCategoryRepository.AddAsync(actionCategory);
                    existingActionCategories.Add(actionCategory);
                }

                var existingActions = await actionRepository.GetByActionCategoryIdAsync(actionCategory.Id);
                var objectsToCreate = NormalizeObjects(item);

                foreach (var setupSeed in objectsToCreate)
                {
                    var actionName = setupSeed.Name ?? "Default";
                    if (existingActions.Any(a => string.Equals(a.Name, actionName, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    var normalized = NormalizeSetupSeed(setupSeed);
                    var action = ActionEntity.Create(
                        actionCategoryId: actionCategory.Id,
                        name: actionName,
                        builtInValue: setupSeed.BuiltIn ?? item.BuiltIn ?? true,
                        objects: normalized.ObjectsJson,
                        layouts: normalized.LayoutsJson
                    );
                    await actionRepository.AddAsync(action);
                }
            }
        }

        private static List<ActionSeed> NormalizeObjects(ActionCategorySeedItem item)
        {
            if (item.Objects != null)
            {
                return item.Objects;
            }

            if (item.Setup != null)
            {
                return new List<ActionSeed>
                {
                    new ActionSeed
                    {
                        Name = "Default",
                        BuiltIn = item.BuiltIn,
                        Objects = item.Setup.Objects,
                        Steps = item.Setup.Steps,
                        Layouts = item.Setup.Layouts
                    }
                };
            }

            return new List<ActionSeed>
            {
                new ActionSeed
                {
                    Name = "Default",
                    BuiltIn = item.BuiltIn
                }
            };
        }

        private static (string? ObjectsJson, string? LayoutsJson) NormalizeSetupSeed(ActionSeed setupSeed)
        {
            var normalization = NormalizeObjects(setupSeed);
            var objectsJson = normalization.Objects.Count > 0
                ? JsonSerializer.Serialize(normalization.Objects)
                : null;

            var layoutsJson = NormalizeLayouts(setupSeed.Layouts, normalization.IdMap, normalization.RootWorkflowId);
            return (objectsJson, layoutsJson);
        }

        private static (List<ActionWorkflowObject> Objects, Dictionary<string, string> IdMap, string? RootWorkflowId)
            NormalizeObjects(ActionSeed setupSeed)
        {
            var objects = setupSeed.Nodes ?? setupSeed.Objects;
            if ((objects == null || objects.Count == 0) && setupSeed.Steps != null && setupSeed.Steps.Count > 0)
            {
                objects = BuildObjectsFromSteps(setupSeed.Steps);
            }

            if (objects == null)
            {
                return (new List<ActionWorkflowObject>(), new Dictionary<string, string>(), null);
            }

            var root = EnsureRootWorkflow(objects);
            var idMap = new Dictionary<string, string>();
            var allObjects = FlattenObjects(objects).ToList();

            foreach (var obj in allObjects)
            {
                var oldId = obj.Id;
                var newId = Artasoft.Utils.Domain.NanoId.NewNanoId();
                obj.Id = newId;
                if (!string.IsNullOrWhiteSpace(oldId))
                {
                    idMap[oldId] = newId;
                }
            }

            foreach (var obj in allObjects)
            {
                obj.IfSucceeded = NormalizeStepReference(obj.IfSucceeded, idMap);
                obj.IfFailed = NormalizeStepReference(obj.IfFailed, idMap);
            }

            foreach (var obj in allObjects)
            {
                EnsureNodeProperties(obj);
                obj.Prompt = null;
            }

            return (objects, idMap, root?.Id);
        }

        private static ActionWorkflowObject? EnsureRootWorkflow(List<ActionWorkflowObject> objects)
        {
            var root = objects.FirstOrDefault(o => o.IsWorkflow && o.IsMain);
            if (root != null)
            {
                root.IsMain = true;
                return root;
            }

            root = new ActionWorkflowObject
            {
                Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                Type = "workflow_node",
                IsMain = true,
                Name = "Main",
                MaxAttempts = 1,
                Properties = new Dictionary<string, object?>(),
                Nodes = new List<ActionWorkflowObject>()
            };
            objects.Insert(0, root);
            return root;
        }

        private static IEnumerable<ActionWorkflowObject> FlattenObjects(IEnumerable<ActionWorkflowObject> objects)
        {
            foreach (var obj in objects)
            {
                yield return obj;
                if (obj.Nodes != null)
                {
                    foreach (var child in FlattenObjects(obj.Nodes))
                    {
                        yield return child;
                    }
                }
            }
        }

        private static List<ActionWorkflowObject> BuildObjectsFromSteps(List<ActionStep> steps)
        {
            var root = new ActionWorkflowObject
            {
                Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                Type = "workflow_node",
                IsMain = true,
                Name = "Main",
                MaxAttempts = 1,
                Properties = new Dictionary<string, object?>(),
                Nodes = new List<ActionWorkflowObject>()
            };

            var start = new ActionWorkflowObject
            {
                Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                Type = "prerequisite_node",
                Name = "Start"
            };
            var end = new ActionWorkflowObject
            {
                Id = Artasoft.Utils.Domain.NanoId.NewNanoId(),
                Type = "prerequisite_node",
                Name = "End successfully"
            };

            root.Nodes!.Add(start);
            root.Nodes!.Add(end);

            foreach (var step in steps)
            {
                var stepType = step.Type?.ToLowerInvariant() == "background" ? "background_service_node" : "step_node";
                root.Nodes.Add(new ActionWorkflowObject
                {
                    Id = string.IsNullOrWhiteSpace(step.Id) ? Artasoft.Utils.Domain.NanoId.NewNanoId() : step.Id,
                    Type = stepType,
                    Name = step.Name,
                    IfSucceeded = step.IfSucceeded,
                    IfFailed = step.IfFailed,
                    MaxAttempts = step.MaxAttempts,
                    Configuration = step.Configuration,
                    MainStep = step.MainStep,
                    Properties = new Dictionary<string, object?>()
                });
            }

            var mainStep = root.Nodes.FirstOrDefault(c => c.Type == "step_node" && c.MainStep == true);
            if (mainStep != null)
            {
                start.IfSucceeded = $"Step: {{{mainStep.Id}}}";
            }

            return new List<ActionWorkflowObject> { root };
        }

        private static string? NormalizeStepReference(string? value, Dictionary<string, string> idMap)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            if (TryParseStepReference(value, out var stepId))
            {
                return idMap.TryGetValue(stepId, out var mapped) ? $"Step: {{{mapped}}}" : value;
            }

            if (idMap.TryGetValue(value, out var mappedValue))
            {
                return $"Step: {{{mappedValue}}}";
            }

            return value;
        }

        private static bool TryParseStepReference(string value, out string stepId)
        {
            stepId = string.Empty;
            var trimmed = value.Trim();
            if (!trimmed.StartsWith("Step:", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var start = trimmed.IndexOf('{');
            var end = trimmed.IndexOf('}');
            if (start < 0 || end <= start)
            {
                return false;
            }

            stepId = trimmed.Substring(start + 1, end - start - 1);
            return !string.IsNullOrWhiteSpace(stepId);
        }

        private static string? NormalizeLayouts(JsonElement? layouts, Dictionary<string, string> idMap, string? rootWorkflowId)
        {
            if (layouts == null || layouts.Value.ValueKind == JsonValueKind.Undefined || layouts.Value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            JsonNode? node;
            try
            {
                node = JsonNode.Parse(layouts.Value.GetRawText());
            }
            catch
            {
                return null;
            }

            if (node is not JsonObject layoutRoot)
            {
                return null;
            }

            if (layoutRoot["responsivePositions"] is not JsonObject responsive)
            {
                return layoutRoot.ToJsonString();
            }

            foreach (var entry in responsive.ToList())
            {
                if (entry.Value is not JsonObject layoutObj)
                {
                    continue;
                }

                if (layoutObj["objects"] is JsonArray objectsArray)
                {
                    foreach (var objNode in objectsArray.OfType<JsonObject>())
                    {
                        UpdateLayoutObjectIds(objNode, idMap);
                    }
                    continue;
                }

                if (rootWorkflowId == null)
                {
                    continue;
                }

                var childrenArray = new JsonArray();
                foreach (var posEntry in layoutObj.ToList())
                {
                    if (posEntry.Value is not JsonObject position) continue;
                    var childId = posEntry.Key;
                    if (idMap.TryGetValue(childId, out var mapped))
                    {
                        childId = mapped;
                    }

                    childrenArray.Add(new JsonObject
                    {
                        ["id"] = childId,
                        ["position"] = position
                    });
                }

                layoutObj.Clear();
                layoutObj["objects"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["id"] = rootWorkflowId,
                        ["children"] = childrenArray
                    }
                };
            }

            return layoutRoot.ToJsonString();
        }

        private static void UpdateLayoutObjectIds(JsonObject objNode, Dictionary<string, string> idMap)
        {
            if (objNode["id"] is JsonValue idValue && idValue.TryGetValue(out string? id) && id != null)
            {
                if (idMap.TryGetValue(id, out var mapped))
                {
                    objNode["id"] = mapped;
                }
            }

            if (objNode["children"] is JsonArray children)
            {
                foreach (var childNode in children.OfType<JsonObject>())
                {
                    if (childNode["id"] is JsonValue childIdValue && childIdValue.TryGetValue(out string? childId) && childId != null)
                    {
                        if (idMap.TryGetValue(childId, out var mappedChild))
                        {
                            childNode["id"] = mappedChild;
                        }
                    }
                }
            }
        }

        private static void EnsureNodeProperties(ActionWorkflowObject obj)
        {
            if (!(string.Equals(obj.Type, "step_node", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(obj.Type, "background_service_node", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            var functionality = obj.Functionality?.Trim().ToLowerInvariant();
            if (functionality != "ai_agent" && functionality != "api_request")
            {
                return;
            }

            var properties = NormalizeProperties(obj.Properties);
            if (functionality == "ai_agent")
            {
                var aiAgent = EnsureMap(properties, "aiAgent");
                aiAgent.TryAdd("prompt", "");
                var configuration = EnsureMap(aiAgent, "configuration");
                var providerAndModel = EnsureMap(configuration, "providerAndModel");
                providerAndModel.TryAdd("ProviderId", "");
                providerAndModel.TryAdd("ModelId", "");
                var chatOption = EnsureMap(configuration, "chatOption");
                chatOption.TryAdd("chatOptionId", "");
                chatOption.TryAdd("chatOptionSetup", "");
                var conversationProfile = EnsureMap(configuration, "conversationProfile");
                conversationProfile.TryAdd("conversationProfileId", "");
                conversationProfile.TryAdd("conversationProfileSetup", "");
            }
            else if (functionality == "api_request")
            {
                if (!properties.ContainsKey("apiRequest"))
                {
                    properties["apiRequest"] = new Dictionary<string, object?>();
                }
            }

            obj.Properties = properties;
        }

        private static Dictionary<string, object?> NormalizeProperties(object? properties)
        {
            if (properties is Dictionary<string, object?> typed)
            {
                return new Dictionary<string, object?>(typed);
            }

            if (properties is JsonElement element && element.ValueKind == JsonValueKind.Object)
            {
                try
                {
                    return JsonSerializer.Deserialize<Dictionary<string, object?>>(element.GetRawText()) ??
                           new Dictionary<string, object?>();
                }
                catch
                {
                    return new Dictionary<string, object?>();
                }
            }

            if (properties is JsonObject jsonObject)
            {
                return JsonSerializer.Deserialize<Dictionary<string, object?>>(jsonObject.ToJsonString()) ??
                       new Dictionary<string, object?>();
            }

            return new Dictionary<string, object?>();
        }

        private static Dictionary<string, object?> EnsureMap(Dictionary<string, object?> parent, string key)
        {
            if (parent.TryGetValue(key, out var existing))
            {
                if (existing is Dictionary<string, object?> dict)
                {
                    return dict;
                }
                if (existing is JsonElement element && element.ValueKind == JsonValueKind.Object)
                {
                    var parsed = JsonSerializer.Deserialize<Dictionary<string, object?>>(element.GetRawText()) ??
                                 new Dictionary<string, object?>();
                    parent[key] = parsed;
                    return parsed;
                }
                if (existing is JsonObject jsonObject)
                {
                    var parsed = JsonSerializer.Deserialize<Dictionary<string, object?>>(jsonObject.ToJsonString()) ??
                                 new Dictionary<string, object?>();
                    parent[key] = parsed;
                    return parsed;
                }
            }

            var created = new Dictionary<string, object?>();
            parent[key] = created;
            return created;
        }

        public class ActionCategorySeedItem
        {
            [JsonPropertyName("action-category")]
            public ActionCategoryData? ActionCategory { get; set; }

            [JsonPropertyName("actions")]
            public List<ActionSeed>? Actions { get; set; }

            public string Name { get; set; } = default!;
            public string? Description { get; set; }
            public bool? BuiltIn { get; set; }
            public List<ActionSeed>? Objects { get; set; }
            public ActionSeed? Setup { get; set; }
        }

        public class ActionCategoryData
        {
            public string Name { get; set; } = default!;
            public string? Description { get; set; }
            public bool? BuiltIn { get; set; }
        }

        public class ActionSeed
        {
            public string? Name { get; set; }
            public string? Description { get; set; }
            public bool? BuiltIn { get; set; }
            public List<ActionWorkflowObject>? Nodes { get; set; }
            public List<ActionWorkflowObject>? Objects { get; set; }
            public List<ActionStep>? Steps { get; set; }
            public JsonElement? Layouts { get; set; }
            public List<JsonElement>? Properties { get; set; }
        }

        public class ActionWorkflowObject
        {
            public string? Id { get; set; }
            public string Type { get; set; } = "step_node";
            public bool IsMain { get; set; }
            public string Name { get; set; } = default!;
            public string? Functionality { get; set; }
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? Prompt { get; set; }
            public string? IfSucceeded { get; set; }
            public string? IfFailed { get; set; }
            public int MaxAttempts { get; set; } = 1;
            public object? Configuration { get; set; }
            public bool? MainStep { get; set; }
            public object? Properties { get; set; }
            public List<ActionWorkflowObject>? Nodes { get; set; }

            public bool IsWorkflow => string.Equals(Type, "workflow_node", StringComparison.OrdinalIgnoreCase);
        }

        public class ActionStep
        {
            public string? Id { get; set; }
            public string Type { get; set; } = "flow";
            public string Name { get; set; } = default!;
            public string? Prompt { get; set; }
            public string? IfSucceeded { get; set; }
            public string? IfFailed { get; set; }
            public int MaxAttempts { get; set; }
            public object? Configuration { get; set; }
            public bool MainStep { get; set; }
        }
    }
}

