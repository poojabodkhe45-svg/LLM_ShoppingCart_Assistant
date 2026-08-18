namespace CartGenie.Api.Controllers;

/// <summary>
/// There's no authentication in this version of the app (intentionally
/// scoped out - see the project README), so the cart and AI chat session
/// are both keyed by an anonymous session id that the frontend generates
/// once (a GUID stored in localStorage) and sends on every request via the
/// X-Session-Id header. This keeps multiple browser tabs/users on the same
/// machine from sharing a cart, without needing real accounts yet.
///
/// When auth is added later, swap this for the authenticated user's id and
/// the rest of the cart/AI code doesn't need to change - it already just
/// takes a "sessionId" string.
/// </summary>
public static class SessionIdResolver
{
    public const string HeaderName = "X-Session-Id";

    public static string Resolve(HttpRequest request)
    {
        if (request.Headers.TryGetValue(HeaderName, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            return value.ToString();
        }

        // Fallback so API calls made without the header (e.g. via Swagger)
        // still work, rather than failing outright.
        return "anonymous-default-session";
    }
}
