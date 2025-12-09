using System.Net.Http;
using Application;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class VertexImagen4FastForImageGenerationAiProviderService : VertexImagenBaseAiProviderService
    {
        public VertexImagen4FastForImageGenerationAiProviderService(
            ILogger<VertexImagen4FastForImageGenerationAiProviderService> logger,
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
            : base(logger, httpClientFactory, aiProviderRepository)
        {
        }
    }
}

