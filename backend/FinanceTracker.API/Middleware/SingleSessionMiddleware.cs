using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FinanceTracker.Application.Interfaces;

namespace FinanceTracker.API.Middleware;

public class SingleSessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx, IUserRepository userRepository)
    {
        if (ctx.User?.Identity?.IsAuthenticated == true
            && !ctx.Request.Path.StartsWithSegments("/api/auth/refresh")
            && !ctx.Request.Path.StartsWithSegments("/api/auth/logout"))
        {
            var idStr = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var jti = ctx.User.FindFirstValue(JwtRegisteredClaimNames.Jti);

            if (Guid.TryParse(idStr, out var userId) && !string.IsNullOrEmpty(jti))
            {
                var user = await userRepository.GetByIdAsync(userId);
                if (user == null || user.ActiveSessionJti != jti)
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    ctx.Response.ContentType = "application/json";
                    await ctx.Response.WriteAsJsonAsync(new
                    {
                        detail = "Session invalidated by a newer sign-in."
                    });
                    return;
                }
            }
        }
        await next(ctx);
    }
}
