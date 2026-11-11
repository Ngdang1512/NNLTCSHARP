namespace QuanLyThuVien.Domain.Enums;

public static class DataPermissions
{
    public const int None = 0;
    public const int View = 1 << 0;
    public const int Create = 1 << 1;
    public const int Update = 1 << 2;
    public const int Delete = 1 << 3;
    public const int Export = 1 << 4;
    public const int Full = View | Create | Update | Delete | Export;

    public static bool IsValid(int permissions) => (permissions & ~Full) == 0;

    public static bool Includes(int permissions, int required) => (permissions & required) == required;
}
