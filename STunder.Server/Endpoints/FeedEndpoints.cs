namespace STunder.Server.Endpoints;

internal static class FeedEndpoints
{
    public static IEndpointRouteBuilder MapFeedEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/feed, POST /api/feed/responses
        return app;
    }
}
