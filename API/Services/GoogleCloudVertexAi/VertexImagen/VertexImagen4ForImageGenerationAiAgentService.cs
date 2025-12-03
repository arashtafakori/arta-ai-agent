using System.Net.Http;
using Application;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class VertexImagen4ForImageGenerationAiAgentService : VertexImagenBaseAiAgentService
    {
        public VertexImagen4ForImageGenerationAiAgentService(
            ILogger<VertexImagen4ForImageGenerationAiAgentService> logger,
            IHttpClientFactory httpClientFactory,
            IAiAgentRepository aiAgentRepository)
            : base(logger, httpClientFactory, aiAgentRepository)
        {
        }
    }
}

