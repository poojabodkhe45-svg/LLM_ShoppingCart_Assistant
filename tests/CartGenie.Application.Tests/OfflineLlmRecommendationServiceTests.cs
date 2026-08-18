using CartGenie.Application.Common.Interfaces;
using CartGenie.Infrastructure.Ai.Offline;
using Xunit;

namespace CartGenie.Application.Tests;

public class OfflineLlmRecommendationServiceTests
{
    private readonly OfflineLlmRecommendationService _service = new();

    private static List<RetrievedProduct> SampleCatalog() => new()
    {
        new RetrievedProduct(1, "Conference Table 10-Seat", "Large table", "Office Furniture", "Steelcase", 1899m, "Seats 10", 0.91),
        new RetrievedProduct(2, "Ergonomic Office Chair", "Adjustable chair", "Office Furniture", "Herman Miller", 349m, "Lumbar support", 0.83),
        new RetrievedProduct(3, "65-inch 4K Smart TV", "Large display", "Electronics", "Samsung", 799m, "4K UHD", 0.78),
        new RetrievedProduct(4, "Short-Throw Projector", "Compact projector", "Conference Equipment", "Epson", 649m, "1080p", 0.74),
        new RetrievedProduct(5, "Conference Camera", "PTZ camera", "Conference Equipment", "Logitech", 399m, "4K", 0.70),
    };

    [Fact]
    public async Task GenerateRecommendationsAsync_FreshRequest_ReturnsItemsFromCandidates()
    {
        var result = await _service.GenerateRecommendationsAsync(
            "Setup a new office conference room",
            SampleCatalog(),
            conversationHistory: Array.Empty<ChatTurn>(),
            previousRecommendations: null);

        Assert.NotEmpty(result.Items);
        Assert.All(result.Items, item => Assert.Contains(item.ProductId, SampleCatalog().Select(p => p.ProductId)));
    }

    [Fact]
    public async Task GenerateRecommendationsAsync_ReplaceFollowUp_SwapsTheNamedItem()
    {
        var previous = new List<RecommendedItem>
        {
            new(3, "65-inch 4K Smart TV", 1, "Presentation display", 0.8, 799m),
            new(1, "Conference Table 10-Seat", 1, "Main table", 0.9, 1899m),
        };

        var result = await _service.GenerateRecommendationsAsync(
            "Replace the TV with a projector",
            SampleCatalog(),
            conversationHistory: Array.Empty<ChatTurn>(),
            previousRecommendations: previous);

        Assert.DoesNotContain(result.Items, i => i.ProductId == 3);
        Assert.Contains(result.Items, i => i.ProductId == 4); // the projector
        Assert.Contains(result.Items, i => i.ProductId == 1); // untouched item preserved
    }

    [Fact]
    public async Task GenerateRecommendationsAsync_AddMoreFollowUp_IncreasesQuantity()
    {
        var previous = new List<RecommendedItem>
        {
            new(2, "Ergonomic Office Chair", 4, "Seating", 0.85, 349m),
        };

        var result = await _service.GenerateRecommendationsAsync(
            "Add 2 more chairs",
            SampleCatalog(),
            conversationHistory: Array.Empty<ChatTurn>(),
            previousRecommendations: previous);

        var chair = result.Items.Single(i => i.ProductId == 2);
        Assert.Equal(6, chair.Quantity);
    }

    [Fact]
    public async Task GenerateRecommendationsAsync_NoCandidates_ReturnsEmptyListWithExplanation()
    {
        var result = await _service.GenerateRecommendationsAsync(
            "Setup something obscure",
            retrievedProducts: Array.Empty<RetrievedProduct>(),
            conversationHistory: Array.Empty<ChatTurn>(),
            previousRecommendations: null);

        Assert.Empty(result.Items);
        Assert.False(string.IsNullOrWhiteSpace(result.AssistantMessage));
    }
}
