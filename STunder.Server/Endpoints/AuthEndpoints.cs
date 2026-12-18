namespace STunder.Server.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/auth/login, POST /api/auth/logout, GET/PUT /api/me
        return app;
    }
}
