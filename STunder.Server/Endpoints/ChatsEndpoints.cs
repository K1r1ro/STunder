namespace STunder.Server.Endpoints;

internal static class ChatsEndpoints
{
    public static IEndpointRouteBuilder MapChatsEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/chats, GET/POST /api/chats/{id}/messages
        return app;
    }
}
