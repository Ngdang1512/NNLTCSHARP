namespace QuanLyThuVien.Api.Middleware;

public sealed class MustChangePasswordMiddleware(RequestDelegate next)
{
    private static readonly HashSet<PathString> AllowedPaths =
    [
        new("/api/auth/me"),
        new("/api/auth/logout"),
        new("/api/auth/change-password")
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        var mustChangePassword = context.User.Identity?.IsAuthenticated == true
            && string.Equals(context.User.FindFirst("must_change_password")?.Value, "true", StringComparison.OrdinalIgnoreCase);

        if (mustChangePassword && !AllowedPaths.Contains(context.Request.Path))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await Results.Problem(
                title: "Bạn cần đổi mật khẩu trước khi tiếp tục.",
                detail: "Mật khẩu hiện tại là mật khẩu tạm. Hãy gọi chức năng đổi mật khẩu để mở các nghiệp vụ khác.",
                statusCode: StatusCodes.Status403Forbidden)
                .ExecuteAsync(context);
            return;
        }

        await next(context);
    }
}
