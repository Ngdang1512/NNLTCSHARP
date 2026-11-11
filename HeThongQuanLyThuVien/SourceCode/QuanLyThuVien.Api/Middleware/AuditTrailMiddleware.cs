using System.Security.Claims;
using QuanLyThuVien.Api.Services;
using QuanLyThuVien.Application.DTOs;

namespace QuanLyThuVien.Api.Middleware;

public sealed class AuditTrailMiddleware(RequestDelegate next, ILogger<AuditTrailMiddleware> logger)
{
    private static readonly HashSet<string> MutatingMethods =
        [HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete];

    public async Task InvokeAsync(HttpContext context, AuditTrailService auditTrail)
    {
        await next(context);

        if (!MutatingMethods.Contains(context.Request.Method)
            || context.User.Identity?.IsAuthenticated != true)
            return;

        var entry = new AuditLogDto
        {
            ThoiGianUtc = DateTime.UtcNow,
            TenDangNhap = context.User.Identity.Name ?? "(không xác định)",
            VaiTro = context.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            HanhDong = context.Request.Method,
            DuongDan = context.Request.Path.Value ?? "/",
            MaTrangThai = context.Response.StatusCode,
            ThanhCong = context.Response.StatusCode is >= 200 and < 400,
            DiaChiIp = context.Connection.RemoteIpAddress?.ToString()
        };

        try { await auditTrail.AppendAsync(entry, CancellationToken.None); }
        catch (Exception exception) { logger.LogError(exception, "Không thể ghi nhật ký thao tác."); }
    }
}
