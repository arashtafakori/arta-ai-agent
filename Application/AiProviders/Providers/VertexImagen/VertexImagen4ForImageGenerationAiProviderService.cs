using System.Net.Http;
using Domain;
using Microsoft.Extensions.Logging;

namespace Application.AiProviders.Providers.VertexImagen
{
    public class VertexImagen4ForImageGenerationAiProviderService : VertexImagenBaseAiProviderService
    {
        public VertexImagen4ForImageGenerationAiProviderService(
            ILogger<VertexImagen4ForImageGenerationAiProviderService> logger,
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
            : base(logger, httpClientFactory, aiProviderRepository)
        {
        }
    }
}


