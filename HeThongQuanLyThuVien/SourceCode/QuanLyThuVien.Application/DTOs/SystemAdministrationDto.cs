namespace QuanLyThuVien.Application.DTOs;

public sealed class AuditLogDto
{
    public DateTime ThoiGianUtc { get; init; }
    public string TenDangNhap { get; init; } = string.Empty;
    public string VaiTro { get; init; } = string.Empty;
    public string HanhDong { get; init; } = string.Empty;
    public string DuongDan { get; init; } = string.Empty;
    public int MaTrangThai { get; init; }
    public bool ThanhCong { get; init; }
    public string? DiaChiIp { get; init; }
}
