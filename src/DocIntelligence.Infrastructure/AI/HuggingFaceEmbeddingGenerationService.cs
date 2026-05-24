using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Embeddings;

namespace DocIntelligence.Infrastructure.AI;

/// <summary>
/// ITextEmbeddingGenerationService backed by the HuggingFace Inference API.
///
/// Why hand-rolled instead of Microsoft.SemanticKernel.Connectors.HuggingFace?
/// That connector only ships as a preview package whose version numbering is
/// out of sync with the stable SK 1.30.x releases we target.
/// The HF Inference API itself is a one-request REST call, so the
/// implementation is trivial and keeps our dependency tree clean.
///
/// API contract:
///   POST https://api-inference.huggingface.co/pipeline/feature-extraction/{model}
///   Authorization: Bearer {token}
///   Body: { "inputs": ["text1", "text2", ...] }
///   Response: [[float, ...], [float, ...], ...]
///
/// Free tier: No hard token limit for inference; cold-start on first call (~20 s).
/// Model: sentence-transformers/all-MiniLM-L6-v2 → 384-dimensional vectors.
/// Keep Qdrant:VectorSize = 384 in appsettings.json in sync with this.
/// </summary>
public sealed class HuggingFaceEmbeddingGenerationService : ITextEmbeddingGenerationService
{
    private readonly HttpClient _http;
    private readonly string _model;

    // SK requires every service to expose its attributes via this dictionary.
    public IReadOnlyDictionary<string, object?> Attributes { get; }

    public HuggingFaceEmbeddingGenerationService(
        string model,
        string apiKey,
        HttpClient? httpClient = null)
    {
        _model = model;
        _http = httpClient ?? new HttpClient();
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);

        Attributes = new Dictionary<string, object?>
        {
            ["ModelId"] = model
        };
    }

    public async Task<IList<ReadOnlyMemory<float>>> GenerateEmbeddingsAsync(
        IList<string> data,
        Kernel? kernel = null,
        CancellationToken cancellationToken = default)
    {
        // HuggingFace migrated from api-inference.huggingface.co to router.huggingface.co in 2025.
        // The old hostname no longer resolves in DNS.
        var url = $"https://router.huggingface.co/hf-inference/models/{_model}/pipeline/feature-extraction";

        var payload = JsonSerializer.Serialize(new { inputs = data });
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");

        var response = await _http.PostAsync(url, content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        // Response shape: [[f, f, ...], [f, f, ...]]
        var raw = JsonSerializer.Deserialize<float[][]>(json)
            ?? throw new InvalidOperationException("HuggingFace returned an unexpected response format.");

        return raw.Select(vec => new ReadOnlyMemory<float>(vec)).ToList();
    }
}
