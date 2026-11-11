namespace QuanLyThuVien.Domain.Entities;

public sealed class CauHinhTienPhat
{
    public byte Id { get; set; }
    public decimal MucPhatMoiNgay { get; set; }
    public int SoSachMuonToiDa { get; set; } = 5;
    public int SoNgayMuon { get; set; } = 14;
    public int SoLanGiaHanToiDa { get; set; } = 2;
    public int SoNgayMoiLanGiaHan { get; set; } = 7;
    public int SoNgayQuaHanKhoaThe { get; set; } = 30;
    public int ThoiHanTheThang { get; set; } = 12;
    public DateTime CapNhatLuc { get; set; }
}
