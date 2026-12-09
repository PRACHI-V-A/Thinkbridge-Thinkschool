
using System.Text;
namespace QuotesApi.Auth;

public static class AuthExtensions
{
    public static WebApplication MapAuthEndpoints(
        this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (
            LoginRequest request,
            AuthService authService,
            JwtTokenService jwtTokenService,
            RefreshTokenService refreshTokenService,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["credentials"] = new[]
                        {
                            "Email and password are required."
                        }
                    });
            }

            var user = await authService.AuthenticateAsync(
                request.Email,
                request.Password,
                cancellationToken);

            if (user is null)
                return Results.Unauthorized();

            var token = jwtTokenService.GenerateToken(user);
            var refreshToken = await refreshTokenService.CreateAsync(
    user, cancellationToken);

           return Results.Ok(new
{
    access_token = token.Token,
    expires_in = token.ExpiresIn,
    refresh_token = refreshToken
});
        });

        return app;
    }
}
