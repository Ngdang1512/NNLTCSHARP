using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Infrastructure.Persistence;

namespace QuanLyThuVien.Api.Services;

public static class DatabaseSchemaInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.TaiKhoan', N'BatBuocDoiMatKhau') IS NULL
            BEGIN
                ALTER TABLE dbo.TaiKhoan
                    ADD BatBuocDoiMatKhau bit NOT NULL
                        CONSTRAINT DF_TaiKhoan_BatBuocDoiMatKhau DEFAULT (0);
            END;

            IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.TaiKhoan', N'QuyenDuLieu') IS NULL
            BEGIN
                ALTER TABLE dbo.TaiKhoan
                    ADD QuyenDuLieu int NOT NULL
                        CONSTRAINT DF_TaiKhoan_QuyenDuLieu DEFAULT (31);
                -- Dùng SQL động vì SQL Server biên dịch toàn bộ batch trước khi chạy
                -- ALTER TABLE; nếu tham chiếu trực tiếp cột mới sẽ báo lỗi 207.
                EXEC(N'UPDATE dbo.TaiKhoan
                       SET QuyenDuLieu = CASE WHEN VaiTro = N''DOC_GIA'' THEN 1 ELSE 31 END;');
                EXEC(N'ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TaiKhoan_QuyenDuLieu
                       CHECK (QuyenDuLieu BETWEEN 0 AND 31);');
            END;

            IF OBJECT_ID(N'dbo.CauHinhTienPhat', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CauHinhTienPhat', N'SoSachMuonToiDa') IS NULL
                ALTER TABLE dbo.CauHinhTienPhat ADD SoSachMuonToiDa int NOT NULL
                    CONSTRAINT DF_CauHinh_SoSachMuonToiDa DEFAULT (5);
            IF OBJECT_ID(N'dbo.CauHinhTienPhat', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CauHinhTienPhat', N'SoNgayMuon') IS NULL
                ALTER TABLE dbo.CauHinhTienPhat ADD SoNgayMuon int NOT NULL
                    CONSTRAINT DF_CauHinh_SoNgayMuon DEFAULT (14);
            IF OBJECT_ID(N'dbo.CauHinhTienPhat', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CauHinhTienPhat', N'SoLanGiaHanToiDa') IS NULL
                ALTER TABLE dbo.CauHinhTienPhat ADD SoLanGiaHanToiDa int NOT NULL
                    CONSTRAINT DF_CauHinh_SoLanGiaHanToiDa DEFAULT (2);
            IF OBJECT_ID(N'dbo.CauHinhTienPhat', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CauHinhTienPhat', N'SoNgayMoiLanGiaHan') IS NULL
                ALTER TABLE dbo.CauHinhTienPhat ADD SoNgayMoiLanGiaHan int NOT NULL
                    CONSTRAINT DF_CauHinh_SoNgayMoiLanGiaHan DEFAULT (7);
            IF OBJECT_ID(N'dbo.CauHinhTienPhat', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CauHinhTienPhat', N'SoNgayQuaHanKhoaThe') IS NULL
                ALTER TABLE dbo.CauHinhTienPhat ADD SoNgayQuaHanKhoaThe int NOT NULL
                    CONSTRAINT DF_CauHinh_SoNgayQuaHanKhoaThe DEFAULT (30);
            IF OBJECT_ID(N'dbo.CauHinhTienPhat', N'U') IS NOT NULL
               AND COL_LENGTH(N'dbo.CauHinhTienPhat', N'ThoiHanTheThang') IS NULL
                ALTER TABLE dbo.CauHinhTienPhat ADD ThoiHanTheThang int NOT NULL
                    CONSTRAINT DF_CauHinh_ThoiHanTheThang DEFAULT (12);

            IF OBJECT_ID(N'dbo.PhieuMuon', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_PhieuMuon_SoLanGiaHan')
                ALTER TABLE dbo.PhieuMuon DROP CONSTRAINT CK_PhieuMuon_SoLanGiaHan;
            IF OBJECT_ID(N'dbo.PhieuMuon', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_PhieuMuon_SoLanGiaHan')
                ALTER TABLE dbo.PhieuMuon ADD CONSTRAINT CK_PhieuMuon_SoLanGiaHan
                    CHECK (SoLanGiaHan BETWEEN 0 AND 10);
            """,
            ct);
    }
}
