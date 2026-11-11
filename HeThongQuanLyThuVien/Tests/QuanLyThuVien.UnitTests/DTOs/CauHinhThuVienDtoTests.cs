using System.ComponentModel.DataAnnotations;
using QuanLyThuVien.Application.DTOs;

namespace QuanLyThuVien.UnitTests.DTOs;

public sealed class CauHinhThuVienDtoTests
{
    [Fact]
    public void CauHinhHopLe_KhongCoLoi()
    {
        var request = new CapNhatCauHinhThuVienDto
        {
            MucPhatMoiNgay = 2000,
            SoSachMuonToiDa = 5,
            SoNgayMuon = 21,
            SoLanGiaHanToiDa = 3,
            SoNgayMoiLanGiaHan = 7,
            SoNgayQuaHanKhoaThe = 15,
            ThoiHanTheThang = 12
        };

        Assert.True(Validator.TryValidateObject(request, new ValidationContext(request), [], true));
    }

    [Fact]
    public void CauHinhVuotGioiHan_BiTuChoi()
    {
        var request = new CapNhatCauHinhThuVienDto
        {
            MucPhatMoiNgay = 0,
            SoSachMuonToiDa = 0,
            SoNgayMuon = 500,
            SoLanGiaHanToiDa = 11,
            SoNgayMoiLanGiaHan = 0,
            SoNgayQuaHanKhoaThe = 0,
            ThoiHanTheThang = 0
        };
        var results = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(request, new ValidationContext(request), results, true));
        Assert.Equal(7, results.Count);
    }
}
