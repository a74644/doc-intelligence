using DocIntelligence.Application.Interfaces;
using DocIntelligence.Infrastructure.AI;
using DocIntelligence.Infrastructure.Parsing;
using DocIntelligence.Infrastructure.Persistence;
using DocIntelligence.Infrastructure.VectorStore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;

namespace DocIntelligence.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        // SQL Server
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(config.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IChatSessionRepository, ChatSessionRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Semantic Kernel — register as singleton (thread-safe)
        //
        // Chat completion: OpenRouter (OpenAI-compatible API, free models available)
        //   Sign up at https://openrouter.ai — free models have ":free" suffix.
        //   Works because OpenRouter mirrors the OpenAI REST contract.
        //
        // Embeddings: HuggingFace Inference API (free tier, no local GPU needed)
        //   Sign up at https://huggingface.co and create a read token.
        //   Model: sentence-transformers/all-MiniLM-L6-v2 → 384-dim vectors.
        //   Keep Qdrant:VectorSize in sync with the model's output dimension.

        var openRouterApiKey = config["OpenRouter:ApiKey"]
            ?? throw new InvalidOperationException("OpenRouter:ApiKey is required in configuration.");
        var chatModel = config["OpenRouter:ChatModel"] ?? "nvidia/nemotron-3-super-120b-a12b:free";

        var hfApiKey = config["HuggingFace:ApiKey"]
            ?? throw new InvalidOperationException("HuggingFace:ApiKey is required in configuration.");
        var embeddingModel = config["HuggingFace:EmbeddingModel"] ?? "sentence-transformers/all-MiniLM-L6-v2";

        var kernelBuilder = Kernel.CreateBuilder();

        // OpenRouter uses the same REST schema as OpenAI — just a different base URL + key
        kernelBuilder.AddOpenAIChatCompletion(
            modelId: chatModel,
            apiKey: openRouterApiKey,
            endpoint: new Uri("https://openrouter.ai/api/v1"));

        var kernel = kernelBuilder.Build();
        services.AddSingleton(kernel);
        services.AddSingleton(kernel.GetRequiredService<Microsoft.SemanticKernel.ChatCompletion.IChatCompletionService>());

        // HuggingFace Inference API for embeddings — custom service (no extra NuGet needed).
        // The official SK HuggingFace connector ships only as a preview package whose
        // version doesn't align with SK stable 1.30.x, so we call the REST API directly.
        var hfEmbedder = new HuggingFaceEmbeddingGenerationService(embeddingModel, hfApiKey);
        services.AddSingleton<Microsoft.SemanticKernel.Embeddings.ITextEmbeddingGenerationService>(hfEmbedder);

        services.AddScoped<IEmbeddingService, EmbeddingService>();
        services.AddScoped<IRagService, RagService>();

        // Qdrant — singleton client
        services.AddSingleton<IVectorStoreService, QdrantVectorStoreService>();

        // Parsing
        services.AddScoped<IDocumentParserService, DocumentParserService>();
        services.AddSingleton<IChunkingService, ChunkingService>();

        return services;
    }
}
