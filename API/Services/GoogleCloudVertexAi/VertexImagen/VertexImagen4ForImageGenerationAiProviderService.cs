using System.Net.Http;
using Application;
using Microsoft.Extensions.Logging;

namespace API.Services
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

