using System.Net.Http;
using Application;
using Microsoft.Extensions.Logging;

namespace API.Services
{
    public class VertexImagen4UltraForImageGenerationAiProviderService : VertexImagenBaseAiProviderService
    {
        public VertexImagen4UltraForImageGenerationAiProviderService(
            ILogger<VertexImagen4UltraForImageGenerationAiProviderService> logger,
            IHttpClientFactory httpClientFactory,
            IAiProviderRepository aiProviderRepository)
            : base(logger, httpClientFactory, aiProviderRepository)
        {
        }

        // Can override GenerateImageInternalAsync if parameters differ for Ultra
    }
}

