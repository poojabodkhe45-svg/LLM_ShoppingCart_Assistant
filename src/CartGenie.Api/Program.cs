using CartGenie.Application;
using CartGenie.Application.Common.Interfaces;
using CartGenie.Infrastructure;
using CartGenie.Infrastructure.Persistence;
using CartGenie.Infrastructure.VectorStore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// --- Services -------------------------------------------------------------

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Cart Genie API",
        Version = "v1",
        Description = "AI-powered ecommerce API: catalog, cart, and the AI shopping assistant (RAG over an in-process vector store)."
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// --- Startup: ensure DB exists, seed catalog, build the vector index ------

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<CartGenieDbContext>();

    try
    {
        await DbSeeder.EnsureCreatedAndSeedAsync(dbContext, logger);

        var embeddingService = scope.ServiceProvider.GetRequiredService<IEmbeddingService>();
        var vectorStore = scope.ServiceProvider.GetRequiredService<IVectorStore>();
        await VectorIndexInitializer.InitializeAsync(dbContext, embeddingService, vectorStore, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex,
            "Startup initialization failed. If this is a SQL connection error, check the " +
            "'DefaultConnection' string in appsettings.json - the default targets LocalDB, " +
            "which ships with Visual Studio's ASP.NET workload.");
        throw;
    }
}

// --- Middleware pipeline ----------------------------------------------------

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Cart Genie API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors("AllowAll");

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

// Serve the SPA's index.html for any non-API route that doesn't match a
// static file, so client-side routes (e.g. /product/5) work on refresh.
app.MapFallbackToFile("index.html");

app.Run();
