using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using System.Text.Json;
using System.Collections.Generic;
using System;
using Microsoft.Extensions.DependencyInjection;
using Application;
using API;
using Artasoft.Utils.Api;

namespace ApiTests;

public class AiAgentApiTests : IClassFixture<RepositoryTypeFixture>, IClassFixture<WebApplicationFactory<API.Program>>, IDisposable
{
    private readonly WebApplicationFactory<API.Program> _factory;

    public AiAgentApiTests(WebApplicationFactory<API.Program> factory)
    {
        _factory = factory;
        using (var scope = _factory.Services.CreateScope())
        {
            var aiAgentRepo = scope.ServiceProvider.GetRequiredService<IAiAgentRepository>();
            aiAgentRepo.Clear();
        }
    }

    private HttpClient CreateClient() => _factory.CreateClient();

    private class AiAgentDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? ApiKey { get; set; }
        public bool? IsEnabled { get; set; }
        public string? VersionId { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    [Fact]
    public async Task Can_Create_And_Get_AiAgent()
    {
        using var client = CreateClient();

        var req = new
        {
            Name = "Test Agent",
            ApiKey = "test-api-key-123",
            IsEnabled = true
        };
        var payload = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
        var create = await client.PostAsync("/api/v1/ai-agents", payload);
        create.EnsureSuccessStatusCode();
        var created = JsonSerializer.Deserialize<ApiResponse<AiAgentDto>>(await create.Content.ReadAsStringAsync(), JsonTestHelper.Options);

        Assert.NotNull(created);
        Assert.True(created!.Success);
        Assert.NotNull(created.Data);
        Assert.Equal("Test Agent", created.Data.Name);
        Assert.Equal("test-api-key-123", created.Data.ApiKey);
        Assert.True(created.Data.IsEnabled);
        Assert.False(string.IsNullOrWhiteSpace(created.Data.Id));

        var get = await client.GetAsync("/api/v1/ai-agents");
        get.EnsureSuccessStatusCode();
        var list = JsonSerializer.Deserialize<ApiResponse<List<AiAgentDto>>>(await get.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(list);
        Assert.True(list!.Success);
        Assert.Single(list.Data!);
        Assert.Equal("Test Agent", list.Data[0].Name);
    }

    [Fact]
    public async Task Can_Update_AiAgent()
    {
        using var client = CreateClient();

        var req = new
        {
            Name = "Original Agent",
            ApiKey = "original-key",
            IsEnabled = true
        };
        var payload = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
        var create = await client.PostAsync("/api/v1/ai-agents", payload);
        create.EnsureSuccessStatusCode();
        var created = JsonSerializer.Deserialize<ApiResponse<AiAgentDto>>(await create.Content.ReadAsStringAsync(), JsonTestHelper.Options);

        var updateReq = new
        {
            Id = created!.Data!.Id,
            Name = "Updated Agent",
            ApiKey = "updated-key",
            IsEnabled = false
        };
        var updatePayload = new StringContent(JsonSerializer.Serialize(updateReq), Encoding.UTF8, "application/json");
        var update = await client.PutAsync("/api/v1/ai-agents", updatePayload);
        update.EnsureSuccessStatusCode();
        var updated = JsonSerializer.Deserialize<ApiResponse<AiAgentDto>>(await update.Content.ReadAsStringAsync(), JsonTestHelper.Options);

        Assert.NotNull(updated);
        Assert.True(updated!.Success);
        Assert.NotNull(updated.Data);
        Assert.Equal("Updated Agent", updated.Data.Name);
        Assert.Equal("updated-key", updated.Data.ApiKey);
        Assert.False(updated.Data.IsEnabled);
    }

    [Fact]
    public async Task Can_Delete_AiAgent()
    {
        using var client = CreateClient();

        var req = new
        {
            Name = "To Delete",
            ApiKey = (string?)null,
            IsEnabled = true
        };
        var payload = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
        var create = await client.PostAsync("/api/v1/ai-agents", payload);
        create.EnsureSuccessStatusCode();
        var created = JsonSerializer.Deserialize<ApiResponse<AiAgentDto>>(await create.Content.ReadAsStringAsync(), JsonTestHelper.Options);

        var delete = await client.DeleteAsync($"/api/v1/ai-agents/{created!.Data!.Id}");
        delete.EnsureSuccessStatusCode();

        var get = await client.GetAsync("/api/v1/ai-agents");
        get.EnsureSuccessStatusCode();
        var list = JsonSerializer.Deserialize<ApiResponse<List<AiAgentDto>>>(await get.Content.ReadAsStringAsync(), JsonTestHelper.Options);
        Assert.NotNull(list);
        Assert.True(list!.Success);
        Assert.Empty(list.Data!);
    }

    [Fact]
    public async Task Cannot_Create_Duplicate_Name()
    {
        using var client = CreateClient();

        var req = new
        {
            Name = "Duplicate Test",
            ApiKey = (string?)null,
            IsEnabled = true
        };
        var payload = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
        var create1 = await client.PostAsync("/api/v1/ai-agents", payload);
        create1.EnsureSuccessStatusCode();

        var create2 = await client.PostAsync("/api/v1/ai-agents", payload);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, create2.StatusCode);
    }

    [Fact]
    public async Task Validates_Required_Name()
    {
        using var client = CreateClient();

        var req = new
        {
            Name = (string?)null,
            ApiKey = (string?)null,
            IsEnabled = true
        };
        var payload = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
        var create = await client.PostAsync("/api/v1/ai-agents", payload);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, create.StatusCode);
    }

    public void Dispose()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var aiAgentRepo = scope.ServiceProvider.GetRequiredService<IAiAgentRepository>();
            aiAgentRepo.Clear();
        }
    }
}
