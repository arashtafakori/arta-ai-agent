using System.Net.Http;
using Application;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class VertexImagen4FastForImageGenerationAiAgentService : VertexImagenBaseAiAgentService
    {
        public VertexImagen4FastForImageGenerationAiAgentService(
            ILogger<VertexImagen4FastForImageGenerationAiAgentService> logger,
            IHttpClientFactory httpClientFactory,
            IAiAgentRepository aiAgentRepository)
            : base(logger, httpClientFactory, aiAgentRepository)
        {
        }
    }
}

