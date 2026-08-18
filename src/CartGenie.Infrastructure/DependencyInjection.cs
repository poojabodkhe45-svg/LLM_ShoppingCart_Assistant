using CartGenie.Application.Common.Interfaces;
using CartGenie.Infrastructure.Ai.Gemini;
using CartGenie.Infrastructure.Ai.Offline;
using CartGenie.Infrastructure.Ai.OpenAi;
using CartGenie.Infrastructure.Persistence;
using CartGenie.Infrastructure.Repositories;
using CartGenie.Infrastructure.VectorStore;
using CartGenie.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CartGenie.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing 'DefaultConnection' connection string in configuration.");

        services.AddDbContext<CartGenieDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(CartGenieDbContext).Assembly.FullName)));

        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IChatSessionRepository, ChatSessionRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IInventorySyncService, InventorySyncService>();

        // Vector store: in-process cosine similarity index. Registered as a
        // singleton because the index is built once at startup and shared
        // (read-only at request time) across all requests.
        services.AddSingleton<IVectorStore, InMemoryCosineVectorStore>();

        // --- AI provider switch -------------------------------------------------
        // Controlled entirely by configuration: "Ai:Provider" = "Offline" | "OpenAi" | "Gemini".
        // Default is "Offline" so the app runs with zero external dependencies
        // out of the box. Both "OpenAi" and "Gemini" swap in real embedding and
        // recommendation services without touching any other layer of the app —
        // because everything in Application depends only on the interfaces
        // IEmbeddingService / ILlmRecommendationService, never on a concrete provider.
        var aiProvider = configuration["Ai:Provider"] ?? "Offline";

        services.Configure<OpenAiOptions>(configuration.GetSection(OpenAiOptions.SectionName));
        services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));

        if (string.Equals(aiProvider, "OpenAi", StringComparison.OrdinalIgnoreCase))
        {
            // AddHttpClient<TInterface, TImplementation> registers the
            // implementation AND wires its HttpClient constructor parameter
            // via the typed-client factory in one step.
            services.AddHttpClient<IEmbeddingService, OpenAiEmbeddingService>();
            services.AddHttpClient<ILlmRecommendationService, OpenAiLlmRecommendationService>();
        }
        else if (string.Equals(aiProvider, "Gemini", StringComparison.OrdinalIgnoreCase))
        {
            // Gemini uses the same typed-client pattern as OpenAI —
            // IEmbeddingService -> GeminiEmbeddingService (text-embedding-004)
            // ILlmRecommendationService -> GeminiLlmRecommendationService (gemini-2.0-flash)
            // All you need is Ai:Provider = "Gemini" and Ai:Gemini:ApiKey in config.
            services.AddHttpClient<IEmbeddingService, GeminiEmbeddingService>();
            services.AddHttpClient<ILlmRecommendationService, GeminiLlmRecommendationService>();
        }
        else
        {
            // Default: fully offline, zero external dependencies.
            services.AddSingleton<IEmbeddingService, OfflineEmbeddingService>();
            services.AddSingleton<ILlmRecommendationService, OfflineLlmRecommendationService>();
        }

        return services;
    }
}
