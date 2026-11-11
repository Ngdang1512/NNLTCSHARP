namespace QuanLyThuVien.Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class EnforceDataPermissionsAttribute : Attribute;

[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireDataPermissionAttribute(int permission) : Attribute
{
    public int Permission { get; } = permission;
}
