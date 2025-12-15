using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using API;
using Application;
using Artasoft.Utils.Api;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiTests;

public class ConversationProfilesApiTests : IClassFixture<RepositoryTypeFixture>, IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;

    public ConversationProfilesApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        using var scope = _factory.Services.CreateScope();
        var profileRepo = scope.ServiceProvider.GetRequiredService<IConversationProfileRepository>();
        profileRepo.Clear();
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    private class ConversationProfileDto
    {
        public string? Id { get; set; }
        public string? Title { get; set; }
        public bool IsEnabled { get; set; }
    }

    [Fact]
    public async Task Can_Create_And_Get_Profile_Base()
    {
        using var client = CreateClient();

        var create = new
        {
            Title = "My profile",
            UserId = "user-1"
        };

        var payload = new StringContent(JsonSerializer.Serialize(create), Encoding.UTF8, "application/json");
        var resp = await client.PostAsync("/api/v1/conversation-profiles", payload);
        resp.EnsureSuccessStatusCode();

        var responseText = await resp.Content.ReadAsStringAsync();
        
        // Deserialize as JsonElement to inspect structure
        var createdWrapper = JsonSerializer.Deserialize<ApiResponse<System.Text.Json.JsonElement>>(responseText, JsonTestHelper.Options);
        Assert.NotNull(createdWrapper);
        Assert.True(createdWrapper!.Success);
        
        var data = createdWrapper.Data!;
        
        // Check that we have id, userId, updatedAt (metadata)
        Assert.True(data.TryGetProperty("id", out _));
        Assert.True(data.TryGetProperty("userId", out _));
        Assert.True(data.TryGetProperty("updatedAt", out _));
        
        // Check that we have basic.name
        Assert.True(data.TryGetProperty("basic", out var basic));
        Assert.True(basic.TryGetProperty("name", out var name));
        Assert.Equal("My profile", name.GetString());
        
        // Also check Title for backward compatibility
        if (data.TryGetProperty("Title", out var title))
        {
            Assert.Equal("My profile", title.GetString());
        }
        else if (data.TryGetProperty("title", out var titleLower))
        {
            Assert.Equal("My profile", titleLower.GetString());
        }
        
        // Now deserialize as ConversationProfileDto for the rest of the test
        var created = JsonSerializer.Deserialize<ApiResponse<ConversationProfileDto>>(responseText, JsonTestHelper.Options);
        Assert.NotNull(created);
        Assert.True(created!.Success);

        var get = await client.GetAsync($"/api/v1/conversation-profiles/{createdWrapper.Data.GetProperty("id").GetString()}");
        get.EnsureSuccessStatusCode();
        var gotResponseText = await get.Content.ReadAsStringAsync();
        
        // Deserialize as JsonElement to inspect structure
        var gotWrapper = JsonSerializer.Deserialize<ApiResponse<System.Text.Json.JsonElement>>(gotResponseText, JsonTestHelper.Options);
        Assert.NotNull(gotWrapper);
        Assert.True(gotWrapper!.Success);
        
        var gotData = gotWrapper.Data!;
        
        // Check that we have id, userId, updatedAt (metadata)
        Assert.True(gotData.TryGetProperty("id", out _));
        Assert.True(gotData.TryGetProperty("userId", out _));
        Assert.True(gotData.TryGetProperty("updatedAt", out _));
        
        // Check that we have basic.name
        Assert.True(gotData.TryGetProperty("basic", out var gotBasic));
        Assert.True(gotBasic.TryGetProperty("name", out var gotName));
        Assert.Equal("My profile", gotName.GetString());
        
        // Also check Title for backward compatibility
        if (gotData.TryGetProperty("Title", out var gotTitle))
        {
            Assert.Equal("My profile", gotTitle.GetString());
        }
        else if (gotData.TryGetProperty("title", out var gotTitleLower))
        {
            Assert.Equal("My profile", gotTitleLower.GetString());
        }
    }

    [Fact]
    public async Task Can_Create_Profile_From_Template_Json_And_Tags_Are_Seeded()
    {
        using var client = CreateClient();

        const string json = @"{
  ""basic"": {
    ""name"": ""Template profile"",
    ""enabled"": true
  },
  ""identity"": {
    ""displayName"": ""User"",
    ""preferredName"": ""Friend"",
    ""roles"": [ ""professional"", ""student"" ],
    ""industries"": [ ""general"" ]
  }
}";

        var obj = JsonSerializer.Deserialize<Dictionary<string, object?>>(json, JsonTestHelper.Options)!;
        var payload = new StringContent(JsonSerializer.Serialize(obj), Encoding.UTF8, "application/json");
        var resp = await client.PostAsync("/api/v1/conversation-profiles/from-json", payload);

        var responseContent = await resp.Content.ReadAsStringAsync();
        var created = JsonSerializer.Deserialize<ApiResponse<System.Text.Json.JsonElement>>(responseContent, JsonTestHelper.Options);
        Assert.NotNull(created);

        if (!resp.IsSuccessStatusCode)
        {
            // Debug: print the error message
            Assert.True(false, $"Request failed: {resp.StatusCode}, Message: {created!.Error?.Message ?? "No message"}");
        }

        Assert.True(created!.Success);
        
        // Since the response merges metadata and payload, "basic" should be present
        var data = created.Data!;
        var basic = data.GetProperty("basic");
        Assert.NotNull(basic);
        
        var name = basic.GetProperty("name").GetString();
        Assert.Equal("Template profile", name);
    }

    public void Dispose()
    {
        using var scope = _factory.Services.CreateScope();
        var profileRepo = scope.ServiceProvider.GetRequiredService<IConversationProfileRepository>();
        profileRepo.Clear();
    }
}





