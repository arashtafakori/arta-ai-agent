using System.Net.Http;
using Application;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class VertexImagen4UltraForImageGenerationAiAgentService : VertexImagenBaseAiAgentService
    {
        public VertexImagen4UltraForImageGenerationAiAgentService(
            ILogger<VertexImagen4UltraForImageGenerationAiAgentService> logger,
            IHttpClientFactory httpClientFactory,
            IAiAgentRepository aiAgentRepository)
            : base(logger, httpClientFactory, aiAgentRepository)
        {
        }

        // Can override GenerateImageInternalAsync if parameters differ for Ultra
    }
}

