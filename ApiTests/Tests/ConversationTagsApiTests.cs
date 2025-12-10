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

public class ConversationTagsApiTests : IClassFixture<RepositoryTypeFixture>, IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;

    public ConversationTagsApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        using var scope = _factory.Services.CreateScope();
        var tagRepo = scope.ServiceProvider.GetRequiredService<IConversationTagRepository>();
        tagRepo.Clear();
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    private class ConversationTagDto
    {
        public string? Id { get; set; }
        public string? EntityName { get; set; }
        public string? TagType { get; set; }
        public string? TagName { get; set; }
    }

    [Fact]
    public async Task Can_Create_List_And_Search_Tags()
    {
        using var client = CreateClient();

        var create = new
        {
            EntityName = "ConversationProfile",
            TagType = "identity.roles",
            TagName = "tester"
        };

        var payload = new StringContent(JsonSerializer.Serialize(create), Encoding.UTF8, "application/json");
        var resp = await client.PostAsync("/api/v1/tags", payload);
        resp.EnsureSuccessStatusCode();

        var created = JsonSerializer.Deserialize<ApiResponse<ConversationTagDto>>(await resp.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(created);
        Assert.True(created!.Success);
        Assert.Equal("ConversationProfile", created.Data!.EntityName);
        Assert.Equal("identity.roles", created.Data!.TagType);
        Assert.Equal("tester", created.Data!.TagName);

        var list = await client.GetAsync("/api/v1/tags?entityName=ConversationProfile&tagType=identity.roles");
        list.EnsureSuccessStatusCode();
        var listed = JsonSerializer.Deserialize<ApiResponse<List<ConversationTagDto>>>(await list.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(listed);
        Assert.True(listed!.Success);
        Assert.Single(listed.Data!);

        var search = await client.GetAsync("/api/v1/tags?entityName=ConversationProfile&tagType=identity.roles&query=test");
        search.EnsureSuccessStatusCode();
        var searched = JsonSerializer.Deserialize<ApiResponse<List<ConversationTagDto>>>(await search.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(searched);
        Assert.True(searched!.Success);
        Assert.Single(searched.Data!);
    }

    [Fact]
    public async Task Duplicate_TagName_In_Same_Scope_Is_Rejected()
    {
        using var client = CreateClient();

        async Task<HttpResponseMessage> Create(string name)
        {
            var req = new
            {
                EntityName = "ConversationProfile",
                TagType = "identity.roles",
                TagName = name
            };
            var payload = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
            return await client.PostAsync("/api/v1/tags", payload);
        }

        var first = await Create("duplicate");
        first.EnsureSuccessStatusCode();

        var second = await Create("duplicate");
        Assert.False(second.IsSuccessStatusCode);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, second.StatusCode);
    }

    public void Dispose()
    {
        using var scope = _factory.Services.CreateScope();
        var tagRepo = scope.ServiceProvider.GetRequiredService<IConversationTagRepository>();
        tagRepo.Clear();
    }
}


