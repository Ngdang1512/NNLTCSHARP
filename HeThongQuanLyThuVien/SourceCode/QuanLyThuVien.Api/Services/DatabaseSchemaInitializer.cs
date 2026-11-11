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
                UPDATE dbo.TaiKhoan
                SET QuyenDuLieu = CASE WHEN VaiTro = N'DOC_GIA' THEN 1 ELSE 31 END;
                ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TaiKhoan_QuyenDuLieu
                    CHECK (QuyenDuLieu BETWEEN 0 AND 31);
            END;
            """,
            ct);
    }
}
