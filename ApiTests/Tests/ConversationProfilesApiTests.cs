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
        var tagRepo = scope.ServiceProvider.GetRequiredService<IConversationTagRepository>();
        profileRepo.Clear();
        tagRepo.Clear();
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
  ""title"": ""Template profile"",
  ""profileVersion"": 1,
  ""isEnabled"": true,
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
        resp.EnsureSuccessStatusCode();

        var created = JsonSerializer.Deserialize<ApiResponse<Dictionary<string, object?>>>(await resp.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(created);
        Assert.True(created!.Success);
        Assert.Equal("Template profile", created.Data!["title"] as string);

        using var scope = _factory.Services.CreateScope();
        var tagRepo = scope.ServiceProvider.GetRequiredService<IConversationTagRepository>();
        var tags = tagRepo.GetForScope("ConversationProfile", "identity.roles");
        Assert.Contains(tags, t => string.Equals(t.TagName, "professional", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(tags, t => string.Equals(t.TagName, "student", StringComparison.OrdinalIgnoreCase));
    }

    public void Dispose()
    {
        using var scope = _factory.Services.CreateScope();
        var profileRepo = scope.ServiceProvider.GetRequiredService<IConversationProfileRepository>();
        var tagRepo = scope.ServiceProvider.GetRequiredService<IConversationTagRepository>();
        profileRepo.Clear();
        tagRepo.Clear();
    }
}


