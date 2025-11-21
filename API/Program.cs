using API;
using Application;
using Microsoft.Extensions.Localization;
using System.Globalization;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.FileProviders;
using System.IO;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using API.Services;
using System.Text;
using System.Net.Http;
using System;
using System.Linq;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Infrastructure.PostgreSQL.Data;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

// Configure logging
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

// Configure localization
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { "en", "fa" };
    options.SetDefaultCulture(supportedCultures[0])
           .AddSupportedCultures(supportedCultures)
           .AddSupportedUICultures(supportedCultures);
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure repository based on environment variable (default to InMemory for tests)
var repositoryType = Environment.GetEnvironmentVariable("REPOSITORY_TYPE") ?? "InMemory";
var pgConn = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING")
             ?? builder.Configuration.GetConnectionString("PostgreSQL");
if (repositoryType == "InMemory")
{
    // Use SQLite-backed repositories for "in-memory" development mode
    var sqliteConn = Environment.GetEnvironmentVariable("SQLITE_CONNECTION_STRING")
                    ?? builder.Configuration.GetConnectionString("Sqlite")
                    ?? "Data Source=ai-agent-service.db";
    if (!sqliteConn.Contains("Cache=Shared", StringComparison.OrdinalIgnoreCase))
    {
        sqliteConn += sqliteConn.Contains(";") ? ";Cache=Shared" : ";Cache=Shared";
    }
    builder.Services.AddScoped<Application.IAiAgentRepository>(provider => new Infrastructure.InMemory.InMemoryAiAgentRepository(sqliteConn));
}
else if (repositoryType == "PostgreSQL")
{
    builder.Services.AddDbContext<Infrastructure.PostgreSQL.Data.ServiceDBContext>(options => options.UseNpgsql(pgConn!));
    builder.Services.AddScoped<Application.IAiAgentRepository, Infrastructure.PostgreSQL.PostgreSqlAiAgentRepository>(provider => new Infrastructure.PostgreSQL.PostgreSqlAiAgentRepository(pgConn!));
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Application.ICurrentUserService, CurrentUserService>();
builder.Services.AddHttpClient(); // Add HttpClientFactory for AI agent services

// Application services
builder.Services.AddScoped<Application.AiAgentService>();
builder.Services.AddScoped<API.Services.GeminiAiAgentService>();
builder.Services.AddScoped<API.Services.DeepseekAiAgentService>();
builder.Services.AddScoped<API.Services.VertexAiAgentService>();
builder.Services.AddScoped<API.Services.TextToSpeechAiAgentService>();

var disableSeeders = (Environment.GetEnvironmentVariable("DISABLE_SEEDERS") ?? string.Empty).ToLowerInvariant() is "1" or "true";
// Disable seeding when using InMemory repositories (e.g., during tests)
if (!disableSeeders && !string.Equals(repositoryType, "InMemory", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<API.Seeders.AiAgentSeeder>();
}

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
var disableAuth = disableAuthEnv || builder.Environment.IsDevelopment() || string.IsNullOrWhiteSpace(identityAuthority);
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

// Apply migrations on startup (only for PostgreSQL)
if (repositoryType == "PostgreSQL")
{
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var context = services.GetRequiredService<ServiceDBContext>();
            context.Database.Migrate();
            Console.WriteLine("Database migration completed successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred during database migration: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }
}

// Configure localization middleware as early as possible so culture is set before other middlewares
app.UseRequestLocalization();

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
app.MapGet("/health", () => Results.Ok());

app.MapControllers();

app.Run();

namespace API
{
    public partial class Program { }
}