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

public sealed class BackupHistoryDto
{
    public Guid Id { get; init; }
    public string TenTep { get; init; } = string.Empty;
    public DateTime TaoLucUtc { get; init; }
    public string NguoiTao { get; init; } = string.Empty;
    public long KichThuocByte { get; init; }
    public string TrangThai { get; init; } = string.Empty;
    public string Loai { get; init; } = string.Empty;
    public string? ThongBao { get; init; }
    public DateTime? KhoiPhucLucUtc { get; init; }
    public string? NguoiKhoiPhuc { get; init; }
}

public sealed class RestoreBackupResultDto
{
    public Guid BackupId { get; init; }
    public DateTime KhoiPhucLucUtc { get; init; }
    public string ThongBao { get; init; } = string.Empty;
}
