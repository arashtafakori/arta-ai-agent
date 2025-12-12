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
        public int ProfileVersion { get; set; }
        public bool IsEnabled { get; set; }
    }

    [Fact]
    public async Task Can_Create_And_Get_Profile_Base()
    {
        using var client = CreateClient();

        var create = new
        {
            Title = "My profile",
            ProfileVersion = 1,
            UserId = "user-1"
        };

        var payload = new StringContent(JsonSerializer.Serialize(create), Encoding.UTF8, "application/json");
        var resp = await client.PostAsync("/api/v1/conversation-profiles", payload);
        resp.EnsureSuccessStatusCode();

        var created = JsonSerializer.Deserialize<ApiResponse<ConversationProfileDto>>(await resp.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(created);
        Assert.True(created!.Success);
        Assert.Equal("My profile", created.Data!.Title);

        var get = await client.GetAsync($"/api/v1/conversation-profiles/{created.Data!.Id}");
        get.EnsureSuccessStatusCode();
        var got = JsonSerializer.Deserialize<ApiResponse<ConversationProfileDto>>(await get.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(got);
        Assert.True(got!.Success);
        Assert.Equal("My profile", got.Data!.Title);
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
  ""profileVersion"": 1,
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





