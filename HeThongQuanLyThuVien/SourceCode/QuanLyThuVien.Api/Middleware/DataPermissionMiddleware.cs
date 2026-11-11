using QuanLyThuVien.Api.Authorization;
using QuanLyThuVien.Domain.Enums;

namespace QuanLyThuVien.Api.Middleware;

public sealed class DataPermissionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var enforce = endpoint?.Metadata.GetMetadata<EnforceDataPermissionsAttribute>() is not null;
        var isLibrarian = context.User.Identity?.IsAuthenticated == true
            && context.User.IsInRole(AccountRoles.Librarian);

        if (enforce && isLibrarian)
        {
            var required = endpoint!.Metadata.GetMetadata<RequireDataPermissionAttribute>()?.Permission
                ?? RequiredByMethod(context.Request.Method);
            var hasValidClaim = int.TryParse(context.User.FindFirst("data_permissions")?.Value, out var granted)
                && DataPermissions.IsValid(granted);
            if (!hasValidClaim || !DataPermissions.Includes(granted, required))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await Results.Problem(
                    title: "Tài khoản chưa được cấp quyền thực hiện thao tác này.",
                    detail: $"Quyền cần có: {PermissionName(required)}.",
                    statusCode: StatusCodes.Status403Forbidden)
                    .ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }

    private static int RequiredByMethod(string method)
    {
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method)) return DataPermissions.View;
        if (HttpMethods.IsPost(method)) return DataPermissions.Create;
        if (HttpMethods.IsPut(method) || HttpMethods.IsPatch(method)) return DataPermissions.Update;
        if (HttpMethods.IsDelete(method)) return DataPermissions.Delete;
        return DataPermissions.View;
    }

    private static string PermissionName(int permission) => permission switch
    {
        DataPermissions.View => "Xem",
        DataPermissions.Create => "Thêm",
        DataPermissions.Update => "Sửa",
        DataPermissions.Delete => "Xóa",
        DataPermissions.Export => "Xuất dữ liệu",
        _ => "Nghiệp vụ dữ liệu"
    };
}
