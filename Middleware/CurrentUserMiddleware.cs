using TeamTaskApi.Data;

namespace TeamTaskApi.Middleware;

public class CurrentUserMiddleware
{
    private readonly RequestDelegate _next;

    public CurrentUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        if (!int.TryParse(context.Request.Headers["X-User-Id"], out int userId))
        {
            context.Response.StatusCode = 401;

            await context.Response.WriteAsJsonAsync(new
            {
                message = "Valid user ID is required."
            });

            return;
        }

        var user = await db.Users.FindAsync(userId);

        if (user == null)
        {
            context.Response.StatusCode = 401;

            await context.Response.WriteAsJsonAsync(new
            {
                message = "User not found."
            });

            return;
        }

        context.Items["CurrentUser"] = user;

        await _next(context);
    }
}