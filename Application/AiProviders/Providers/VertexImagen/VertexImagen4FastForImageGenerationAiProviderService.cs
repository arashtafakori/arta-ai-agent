using System.Net.Http;
using Domain;
using Microsoft.Extensions.Logging;

namespace Application.AiProviders.Providers.VertexImagen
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


