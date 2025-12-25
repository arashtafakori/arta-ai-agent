using System.Threading;
using System.Threading.Tasks;
using API.Controllers;

namespace API.Services
{
    public interface IAiProviderHttpService
    {
        bool IsMultimodal(string model);
        
        Task<ChatResponse> ChatAsync(string aiProviderId, string modelId, string systemMessage, string userMessage, CancellationToken cancellationToken);
        
        Task<ChatResponse> GetTextResponseAsync(string model, string systemMessage, string userMessage, string apiKey, CancellationToken cancellationToken);
        
        // Task<PromptAnalysisResponse> AnalyzePromptAsync(string prompt, string model, string apiKey, CancellationToken cancellationToken);
        
        Task<string?> GenerateImageAsync(string prompt, string apiKey, CancellationToken cancellationToken);
        
        Task<string?> GenerateAudioAsync(string prompt, string apiKey, CancellationToken cancellationToken);
    }
}
