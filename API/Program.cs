using API;
using API.Services;
using Application;
using Application.Actions;
using Infrastructure.InMemory;
using Infrastructure.InMemory.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLogging(logging =>
{
    logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
    logging.AddConsole();
    logging.AddDebug();
});

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure localization
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { "en", "fa" };
    options.SetDefaultCulture(supportedCultures[0])
           .AddSupportedCultures(supportedCultures)
           .AddSupportedUICultures(supportedCultures);
});

// Configure repository based on environment variable (default to InMemory for tests)
string? GetEnvOrNull(string name)
{
    var v = Environment.GetEnvironmentVariable(name);
    return string.IsNullOrWhiteSpace(v) ? null : v;
}
var repositoryType = GetEnvOrNull("REPOSITORY_TYPE");
var mongoConn = GetEnvOrNull("MONGO_CONNECTION_STRING")
                ?? builder.Configuration.GetConnectionString("MongoDB");

if (repositoryType == "InMemory")
{
    builder.Services.AddScoped<IAiProviderRepository>(sp => new InMemoryAiProviderRepository("InMemoryDb", sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IConversationProfileRepository>(sp => new InMemoryConversationProfileRepository("InMemoryDb", sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IChatOptionRepository>(sp => new InMemoryChatOptionRepository("InMemoryDb", sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IChatSessionRepository>(sp => new InMemoryChatSessionRepository("InMemoryDb", sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IChatMessageRepository>(sp => new InMemoryChatMessageRepository("InMemoryDb", sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<Application.Chat.IChatRepository>(sp => new InMemoryChatRepository());
    builder.Services.AddScoped<Application.ChatMessageLogs.IChatMessageLogRepository>(sp => new InMemoryChatMessageLogRepository("InMemoryDb", sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IActionCategoryRepository>(sp => new InMemoryActionCategoryRepository());
    builder.Services.AddScoped<IActionSetupRepository>(sp => new InMemoryActionSetupRepository());
    builder.Services.AddScoped<IActionActivityRepository>(sp => new InMemoryActionActivityRepository());
    builder.Services.AddScoped<IActionActivityLogRepository>(sp => new InMemoryActionActivityLogRepository());
    builder.Services.AddScoped<IActionActivityReportRepository>(sp => new InMemoryActionActivityReportRepository());
    builder.Services.AddScoped<IApiServiceRepository>(sp => new InMemoryApiServiceRepository());
    builder.Services.AddScoped<IApiEndpointRepository>(sp => new InMemoryApiEndpointRepository());
}
else
{
    builder.Services.AddScoped<IAiProviderRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoAiProviderRepository(mongoConn!, sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IConversationProfileRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoConversationProfileRepository(mongoConn!, sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IChatOptionRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoChatOptionRepository(mongoConn!, sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IChatSessionRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoChatSessionRepository(mongoConn!, sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IChatMessageRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoChatMessageRepository(mongoConn!, sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<Application.Chat.IChatRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoChatRepository(mongoConn!));
    builder.Services.AddScoped<Application.ChatMessageLogs.IChatMessageLogRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoChatMessageLogRepository(mongoConn!, sp.GetRequiredService<ICurrentUserService>()));
    builder.Services.AddScoped<IActionCategoryRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoActionCategoryRepository(mongoConn!));
    builder.Services.AddScoped<IActionSetupRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoActionSetupRepository(mongoConn!));
    builder.Services.AddScoped<IActionActivityRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoActionActivityRepository(mongoConn!));
    builder.Services.AddScoped<IActionActivityLogRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoActionActivityLogRepository(mongoConn!));
    builder.Services.AddScoped<IActionActivityReportRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoActionActivityReportRepository(mongoConn!));
    builder.Services.AddScoped<IApiServiceRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoApiServiceRepository(mongoConn!));
    builder.Services.AddScoped<IApiEndpointRepository>(sp => new Infrastructure.MongoDB.Repositories.MongoApiEndpointRepository(mongoConn!));
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Application.ICurrentUserService, CurrentUserService>();
builder.Services.AddHttpClient();

// Application services
builder.Services.AddScoped<Application.AiProviderService>();
builder.Services.AddScoped<Application.ConversationProfileService>();
builder.Services.AddScoped<Application.ChatOptionService>();
builder.Services.AddScoped<Application.Chat.ChatService>();
builder.Services.AddScoped<Application.ChatSessionService>();
builder.Services.AddScoped<Application.Chat.AiChatService>();
builder.Services.AddScoped<Application.Actions.ActionCategoryService>();
builder.Services.AddScoped<Application.Actions.ApiServiceService>();
builder.Services.AddScoped<Application.Actions.ApiEndpointService>();
builder.Services.AddSingleton<ActionRunner>();
builder.Services.AddScoped<Application.ChatMessageLogs.ChatMessageLogService>();
builder.Services.AddScoped<Application.AiProviders.Providers.GeminiAiProviderService>();
builder.Services.AddScoped<Application.AiProviders.Providers.DeepseekAiProviderService>();
builder.Services.AddScoped<Application.AiProviders.Providers.GoogleCloudVertexAiProviderService>();
builder.Services.AddScoped<Application.AiProviders.Providers.VertexImagen.VertexImagen4UltraForImageGenerationAiProviderService>();
builder.Services.AddScoped<Application.AiProviders.Providers.VertexImagen.VertexImagen4ForImageGenerationAiProviderService>();
builder.Services.AddScoped<Application.AiProviders.Providers.VertexImagen.VertexImagen4FastForImageGenerationAiProviderService>();
builder.Services.AddScoped<Application.AiProviders.Providers.GoogleCloudTextToSpeechAiProviderService>();

// Seeders
builder.Services.AddScoped<API.Seeders.AiProviderSeeder>();
builder.Services.AddScoped<API.Seeders.ConversationProfilesSeeder>();
builder.Services.AddScoped<API.Seeders.ChatOptionsSeeder>();
builder.Services.AddScoped<API.Seeders.ActionCategorySeeder>();
builder.Services.AddScoped<API.Seeders.ApiEndpointServicesSeeder>();

var disableSeeders = (Environment.GetEnvironmentVariable("DISABLE_SEEDERS") ?? string.Empty).ToLowerInvariant() is "1" or "true";
// Disable seeding when using InMemory repositories (e.g., during tests)
if (!disableSeeders && !string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<API.Seeders.StartupSeeder>();
}

builder.Services.AddHostedService<Application.Background.TemporaryChatCleanupService>();

// Chronicle HTTP client
var chronicleBaseUrl = Environment.GetEnvironmentVariable("CHRONICLE_BASE_URL")
             ?? builder.Configuration["Chronicle:BaseUrl"]
             ?? string.Empty;
var disableChronicle = (Environment.GetEnvironmentVariable("DISABLE_CHRONICLE") ?? string.Empty).ToLowerInvariant() is "1" or "true";
var serviceName = Environment.GetEnvironmentVariable("SERVICE_NAME")
             ?? builder.Configuration["SERVICE_NAME"]
             ?? string.Empty;
builder.Services.AddScoped<Application.IAccessTokenProvider, HttpContextAccessTokenProvider>();
if (disableChronicle || string.IsNullOrWhiteSpace(chronicleBaseUrl))
{
	builder.Services.AddSingleton<Application.IChronicleClient, API.ChronicleClientService.NoOpChronicleClient>();
}
else
{
	// Use a named HttpClient and a factory to provide the baseUrl dependency explicitly
	builder.Services.AddHttpClient("Chronicle", client =>
	{
		client.Timeout = TimeSpan.FromSeconds(10);
	});
	builder.Services.AddTransient<Application.IChronicleClient>(sp =>
	{
		var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("Chronicle");
		var tokenProvider = sp.GetRequiredService<Application.IAccessTokenProvider>();
		return new API.ChronicleClientService.ChronicleHttpClient(httpClient, chronicleBaseUrl, tokenProvider, serviceName);
	});
}

// Media HTTP client
var mediaBaseUrl = Environment.GetEnvironmentVariable("MEDIA_SERVICE_URL")
             ?? builder.Configuration["Media:BaseUrl"]
             ?? string.Empty;
var disableMedia = (Environment.GetEnvironmentVariable("DISABLE_MEDIA") ?? string.Empty).ToLowerInvariant() is "1" or "true";
builder.Services.AddScoped<Application.IAccessTokenProvider, HttpContextAccessTokenProvider>();
if (disableMedia || string.IsNullOrWhiteSpace(mediaBaseUrl))
{
    builder.Services.AddSingleton<API.MediaClientService.IMediaClient, API.MediaClientService.NoOpMediaClient>();
}
else
{
    builder.Services.AddHttpClient("Media", client =>
    {
        client.Timeout = TimeSpan.FromSeconds(10);
    });
    builder.Services.AddTransient<API.MediaClientService.IMediaClient>(sp =>
    {
        var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("Media");
        var tokenProvider = sp.GetRequiredService<Application.IAccessTokenProvider>();
        return new API.MediaClientService.MediaHttpClient(httpClient, mediaBaseUrl, tokenProvider);
    });
}

// Authentication & Authorization (JWT)
var identityAuthority = Environment.GetEnvironmentVariable("IDENTITY_AUTHORITY")
                      ?? builder.Configuration["Identity:Authority"];
var identityAudience = Environment.GetEnvironmentVariable("IDENTITY_AUDIENCE")
                     ?? builder.Configuration["Identity:Audience"]
                     ?? "arta-baas";
var disableAuthEnv = (Environment.GetEnvironmentVariable("DISABLE_AUTH") ?? string.Empty).ToLowerInvariant() is "1" or "true";
var disableAuth = disableAuthEnv || string.IsNullOrWhiteSpace(identityAuthority);
if (!string.IsNullOrWhiteSpace(identityAuthority) && !disableAuth)
{
	builder.Services
		.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
		.AddJwtBearer(options =>
		{
			options.RequireHttpsMetadata = false;
			var sharedKey = Environment.GetEnvironmentVariable("IDENTITY_SIGNING_KEY")
					   ?? builder.Configuration["Identity:SigningKey"];
			if (!string.IsNullOrWhiteSpace(sharedKey))
			{
				// Validate using shared HMAC key without hitting OIDC metadata
				options.TokenValidationParameters = new TokenValidationParameters
				{
					ValidateIssuer = true,
					ValidateAudience = true,
					ValidateIssuerSigningKey = true,
					ValidateLifetime = true,
					ValidIssuer = identityAuthority,
					ValidAudience = identityAudience,
					IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(sharedKey))
				};
			}
			else
			{
				// Fall back to Authority/Audience which uses OIDC metadata discovery
				options.Authority = identityAuthority;
				options.Audience = identityAudience;
				options.TokenValidationParameters = new TokenValidationParameters
				{
					ValidateIssuer = true,
					ValidateAudience = true,
					ValidateIssuerSigningKey = true,
					ValidateLifetime = true
				};
			}
		});
}
if (disableAuth || string.IsNullOrWhiteSpace(identityAuthority))
{
	builder.Services.AddAuthorization(options =>
	{
		var allowAll = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
			.RequireAssertion(_ => true)
			.Build();
		options.DefaultPolicy = allowAll;
		options.FallbackPolicy = allowAll;
	});
}
else
{
	builder.Services.AddAuthorization();
}
builder.Services.AddCors(options =>
{
	options.AddPolicy("AllowAll", policy =>
	{
		policy
			.AllowAnyOrigin()
			.AllowAnyMethod()
			.AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

// Ensure CORS applies to static files and APIs
app.UseCors("AllowAll");

// Serve static files with CORS headers
app.UseStaticFiles(new StaticFileOptions
{
	OnPrepareResponse = ctx =>
	{
		// Allow cross-origin access to static assets (e.g., images)
		ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
	}
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS already applied above via named policy

if (!string.IsNullOrWhiteSpace(identityAuthority) && !disableAuth)
{
    app.UseAuthentication();
}
app.UseAuthorization();

// Lightweight health check endpoint for reachability probes
// Checks database connectivity
app.MapGet("/health", (IServiceProvider sp) => 
{
    try
    {
        using var scope = sp.CreateScope();
        // Resolving the repository triggers connection/index creation in MongoDB implementation
        var repo = scope.ServiceProvider.GetRequiredService<Application.IAiProviderRepository>();
        return Results.Ok();
    }
    catch
    {
        return Results.StatusCode(503);
    }
});

app.MapControllers();

app.Run();

namespace API
{
    public partial class Program { }
}