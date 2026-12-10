using feedbacker.Application;
using Microsoft.AspNetCore.Mvc;

namespace feedbacker.Server.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService, ILogger<AuthController> logger) : ControllerBase
{
    public sealed record AuthRequest(string? Username, string? Password);

    [HttpPost("register")]
    public async Task<ActionResult<object>> Register(AuthRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.RegisterAsync(
            request.Username ?? string.Empty,
            request.Password ?? string.Empty,
            cancellationToken);

        logger.LogDebug("Registered user {UserId} ({Username})", user.Id.Value, user.Username);

        return Ok(ToResponse(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<object>> Login(AuthRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.LoginAsync(
            request.Username ?? string.Empty,
            request.Password ?? string.Empty,
            cancellationToken);

        if (user is null)
            return Unauthorized(new { message = "Invalid username or password." });

        logger.LogDebug("Logged in user {UserId} ({Username})", user.Id.Value, user.Username);

        return Ok(ToResponse(user));
    }

    private static object ToResponse(UserAccount user) => new
    {
        userId = user.Id.Value,
        username = user.Username,
    };
}
