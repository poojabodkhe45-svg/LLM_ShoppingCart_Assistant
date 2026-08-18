using System.Text.RegularExpressions;
using CartGenie.Application.Common.Interfaces;

namespace CartGenie.Infrastructure.Ai.Offline;

/// <summary>
/// Generates shopping recommendations without calling any external LLM.
/// Strategy:
///   - Start from the vector-store-retrieved candidates (already ranked by
///     semantic similarity to the prompt).
///   - Apply lightweight rule-based adjustments for common follow-up intents
///     ("replace X with Y", "add N more chairs", "budget options", "premium
///     options") by re-reading the prompt and the previous recommendation set.
///   - Assign a quantity heuristic (most items default to 1; chairs/cables
///     scale with detected headcount; explicit numbers in the prompt are
///     honored) and a confidence score derived from the similarity score.
///   - Compose a short natural-language assistant reply describing the result.
///
/// This intentionally does NOT try to sound like a generative model writing
/// novel prose - it is honest pattern-matching dressed in a clean response
/// shape. Flip "Ai:Provider" to "OpenAi" to get a real generative LLM
/// driving this same interface.
/// </summary>
public class OfflineLlmRecommendationService : ILlmRecommendationService
{
    private static readonly Regex NumberRegex = new(@"\b(\d+)\b", RegexOptions.Compiled);
    private static readonly Regex ReplaceRegex = new(@"replace\s+(?:the\s+)?(.+?)\s+with\s+(?:a\s+|an\s+)?(.+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AddMoreRegex = new(@"add\s+(\d+)?\s*(?:more\s+)?(.+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] SarcasticDeclineReplies = new[]
    {
        "I'd love to help you with that, but my intelligence is strictly limited to office furniture and tech gear. Would you like a comfortable ergonomic chair to sit on while you ask Google?",
        "That sounds fascinating! However, as a shopping assistant, I only understand things like keyboards, monitors, and desks. Want to shop for those instead?",
        "I'm programmed to build shopping lists, not solve the secrets of the universe. If you need a high-end monitor to write your essays on, I'm your genie!",
        "A coding/general question? I'm an AI shopping genie, not Stack Overflow. But if you need a comfortable setup to sit in while debugging, let's look at some chairs!",
        "Fascinating request! But since my database only has tables for products and shopping carts, I'm completely lost. Can we get back to shopping?"
    };

    private static bool IsRelevantToEcommerce(string prompt)
    {
        var promptLower = prompt.ToLowerInvariant();
        string[] allowedKeywords = new[]
        {
            "setup", "build", "furnish", "office", "gaming", "product", "item", "cart", 
            "add", "buy", "price", "shop", "inventory", "description", "features", "list", 
            "monitor", "chair", "desk", "laptop", "headset", "keyboard", "mouse", "cable", 
            "camera", "tv", "speaker", "microphone", "table", "room", "software", "hardware", 
            "network", "router", "switch", "server", "storage", "pc", "console", "headphones",
            "screen", "mount", "lamp", "charger", "mat", "dock", "mug", "cushion", "order",
            "checkout", "place", "receipt", "history", "store", "catalog", "recomm", "what do you sell", "hello", "hi ", "hey",
            "apparel", "clothing", "wear", "shirt", "t-shirt", "hoodie", "jacket", "socks", "cap", "hat", "beanie", "cotton", "fleece",
            "drinkware", "bottle", "mug", "tumbler", "flask", "canteen", "thermos", "cup", "tea", "coffee",
            "stationery", "notebook", "pen", "pencil", "planner", "organizer", "caddy", "journal", "marker", "diary", "paper", "writing"
        };

        foreach (var keyword in allowedKeywords)
        {
            if (promptLower.Contains(keyword))
                return true;
        }

        return false;
    }

    public Task<RecommendationResult> GenerateRecommendationsAsync(
        string userPrompt,
        IReadOnlyList<RetrievedProduct> retrievedProducts,
        IReadOnlyList<ChatTurn> conversationHistory,
        IReadOnlyList<RecommendedItem>? previousRecommendations,
        CancellationToken cancellationToken = default)
    {
        if (!IsRelevantToEcommerce(userPrompt))
        {
            var hash = Math.Abs(userPrompt.GetHashCode());
            var reply = SarcasticDeclineReplies[hash % SarcasticDeclineReplies.Length];
            return Task.FromResult(new RecommendationResult(reply, Array.Empty<RecommendedItem>()));
        }

        var promptLower = userPrompt.ToLowerInvariant();
        var isBudget = promptLower.Contains("budget") || promptLower.Contains("cheap") || promptLower.Contains("affordable");
        var isPremium = promptLower.Contains("premium") || promptLower.Contains("high-end") || promptLower.Contains("high end");

        // Follow-up: "replace X with Y" — try to resolve against previous recs + new retrieval.
        var replaceMatch = ReplaceRegex.Match(userPrompt);
        if (replaceMatch.Success && previousRecommendations is { Count: > 0 })
        {
            var result = HandleReplace(replaceMatch, previousRecommendations, retrievedProducts);
            if (result is not null) return Task.FromResult(result);
        }

        // Follow-up: "add N more <item>" — bump quantity on a matching existing item.
        var addMoreMatch = AddMoreRegex.Match(userPrompt);
        if (addMoreMatch.Success && previousRecommendations is { Count: > 0 } && LooksLikeFollowUp(promptLower))
        {
            var result = HandleAddMore(addMoreMatch, previousRecommendations, retrievedProducts);
            if (result is not null) return Task.FromResult(result);
        }

        // Follow-up: "use budget options" / "show premium products" — re-filter existing set by price tier.
        if (previousRecommendations is { Count: > 0 } && (isBudget || isPremium) && LooksLikeFollowUp(promptLower))
        {
            var result = HandleRetier(previousRecommendations, retrievedProducts, isPremium);
            if (result is not null) return Task.FromResult(result);
        }

        // Default path: fresh recommendation set built from retrieval.
        return Task.FromResult(BuildFreshRecommendations(userPrompt, retrievedProducts, isBudget, isPremium));
    }

    private static bool LooksLikeFollowUp(string promptLower) =>
        !promptLower.Contains("setup") && !promptLower.Contains("build") && !promptLower.Contains("furnish");

    private RecommendationResult BuildFreshRecommendations(
        string userPrompt, IReadOnlyList<RetrievedProduct> retrieved, bool isBudget, bool isPremium)
    {
        var headcount = ExtractHeadcount(userPrompt);
        var candidates = retrieved.AsEnumerable();

        if (isBudget)
            candidates = candidates.OrderBy(p => p.Price).ThenByDescending(p => p.SimilarityScore);
        else if (isPremium)
            candidates = candidates.OrderByDescending(p => p.Price).ThenByDescending(p => p.SimilarityScore);
        else
            candidates = candidates.OrderByDescending(p => p.SimilarityScore);

        // Take one representative product per category so the bundle feels
        // like a complete kit rather than 8 near-duplicate monitors.
        var picked = candidates
            .GroupBy(p => p.Category)
            .Select(g => g.First())
            .OrderByDescending(p => p.SimilarityScore)
            .Take(8)
            .ToList();

        var items = picked.Select(p => new RecommendedItem(
            p.ProductId,
            p.Name,
            QuantityFor(p, headcount),
            BuildReason(p, userPrompt),
            Math.Round(0.55 + 0.4 * Math.Min(1.0, p.SimilarityScore), 2),
            p.Price)).ToList();

        var tierNote = isBudget ? " I focused on budget-friendly options."
            : isPremium ? " I focused on premium options."
            : "";

        var message = items.Count > 0
            ? $"Based on \"{userPrompt}\", here's a recommended set of {items.Count} items.{tierNote} You can remove anything, change quantities, or ask me to swap items before adding them to your cart."
            : "I couldn't find strong matches in the catalog for that request yet — try rephrasing, or browse the Product Listing page directly.";

        return new RecommendationResult(message, items);
    }

    private RecommendationResult? HandleReplace(
        Match match, IReadOnlyList<RecommendedItem> previous, IReadOnlyList<RetrievedProduct> retrieved)
    {
        var targetTerm = match.Groups[1].Value.Trim();
        var replacementTerm = match.Groups[2].Value.Trim();

        var targetItem = previous.FirstOrDefault(p => p.Name.ToLowerInvariant().Contains(targetTerm.ToLowerInvariant()))
            ?? FindBestNameMatch(previous, targetTerm);

        if (targetItem is null) return null;

        var replacement = retrieved
            .Where(p => p.ProductId != targetItem.ProductId)
            .OrderByDescending(p => NameMatchScore(p.Name, replacementTerm) * 10 + p.SimilarityScore)
            .FirstOrDefault();

        if (replacement is null) return null;

        var updated = previous
            .Where(p => p.ProductId != targetItem.ProductId)
            .Append(new RecommendedItem(
                replacement.ProductId, replacement.Name, targetItem.Quantity,
                $"Swapped in to replace \"{targetItem.Name}\" as requested.",
                Math.Round(0.55 + 0.4 * Math.Min(1.0, replacement.SimilarityScore), 2),
                replacement.Price))
            .ToList();

        var message = $"Done — replaced \"{targetItem.Name}\" with \"{replacement.Name}\". Here's the updated list.";
        return new RecommendationResult(message, updated);
    }

    private RecommendationResult? HandleAddMore(
        Match match, IReadOnlyList<RecommendedItem> previous, IReadOnlyList<RetrievedProduct> retrieved)
    {
        var countText = match.Groups[1].Value;
        var itemTerm = match.Groups[2].Value.Trim().TrimEnd('.', '!', '?');
        var extraQty = int.TryParse(countText, out var n) ? n : 1;

        var existing = previous.FirstOrDefault(p => p.Name.ToLowerInvariant().Contains(SingularizeRough(itemTerm)))
            ?? FindBestNameMatch(previous, itemTerm);

        List<RecommendedItem> updated;
        string message;

        if (existing is not null)
        {
            updated = previous.Select(p => p.ProductId == existing.ProductId
                ? p with { Quantity = p.Quantity + extraQty }
                : p).ToList();
            message = $"Added {extraQty} more — \"{existing.Name}\" is now at quantity {existing.Quantity + extraQty}.";
        }
        else
        {
            // Not in the current set yet — try to find and add it fresh from retrieval.
            var match2 = retrieved.OrderByDescending(p => NameMatchScore(p.Name, itemTerm) * 10 + p.SimilarityScore).FirstOrDefault();
            if (match2 is null) return null;

            updated = previous.Append(new RecommendedItem(
                match2.ProductId, match2.Name, extraQty,
                "Added based on your follow-up request.",
                Math.Round(0.55 + 0.4 * Math.Min(1.0, match2.SimilarityScore), 2),
                match2.Price)).ToList();
            message = $"Added \"{match2.Name}\" (x{extraQty}) to your list.";
        }

        return new RecommendationResult(message, updated);
    }

    private RecommendationResult HandleRetier(
        IReadOnlyList<RecommendedItem> previous, IReadOnlyList<RetrievedProduct> retrieved, bool premium)
    {
        var retrievedByCategory = retrieved.ToList();
        var updated = new List<RecommendedItem>();

        foreach (var item in previous)
        {
            var sameFamily = retrievedByCategory
                .Where(p => NameMatchScore(p.Name, item.Name) > 0 || p.ProductId == item.ProductId)
                .ToList();

            if (sameFamily.Count == 0)
            {
                updated.Add(item);
                continue;
            }

            var chosen = premium
                ? sameFamily.OrderByDescending(p => p.Price).First()
                : sameFamily.OrderBy(p => p.Price).First();

            updated.Add(item with
            {
                ProductId = chosen.ProductId,
                Name = chosen.Name,
                Price = chosen.Price,
                Reason = premium ? "Upgraded to a premium option." : "Switched to a budget-friendly option."
            });
        }

        var message = premium
            ? "Switched the list to premium options where available."
            : "Switched the list to budget-friendly options where available.";

        return new RecommendationResult(message, updated);
    }

    private static RecommendedItem? FindBestNameMatch(IReadOnlyList<RecommendedItem> items, string term)
    {
        var best = items
            .Select(i => (Item: i, Score: NameMatchScore(i.Name, term)))
            .Where(t => t.Score > 0)
            .OrderByDescending(t => t.Score)
            .FirstOrDefault();
        return best.Item;
    }

    private static int NameMatchScore(string name, string term)
    {
        var nameWords = name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var termWords = term.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return nameWords.Count(nw => termWords.Any(tw => nw.Contains(tw) || tw.Contains(nw)));
    }

    private static string SingularizeRough(string word) =>
        word.EndsWith("s") && word.Length > 3 ? word[..^1] : word;

    private static int? ExtractHeadcount(string prompt)
    {
        var match = Regex.Match(prompt, @"(\d+)\s*(?:employees|people|person|staff|seats?)", RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var n)) return n;
        return null;
    }

    private static int QuantityFor(RetrievedProduct product, int? headcount)
    {
        var name = product.Name.ToLowerInvariant();
        var category = product.Category.ToLowerInvariant();

        if (headcount is int h && h > 0)
        {
            if (name.Contains("chair") || name.Contains("desk")) return h;
            if (name.Contains("cable") || name.Contains("hdmi")) return Math.Max(1, h / 4);
        }

        if (name.Contains("cable") || name.Contains("hdmi")) return 2;
        if (category.Contains("cable")) return 2;

        return 1;
    }

    private static string BuildReason(RetrievedProduct product, string userPrompt)
    {
        var category = product.Category;
        return $"Matches your request for \"{Truncate(userPrompt, 60)}\" — strong fit for {category.ToLowerInvariant()} needs based on its description and features.";
    }

    private static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..max].TrimEnd() + "...";
}
