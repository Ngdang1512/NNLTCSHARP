using System.Data;
using System.Data.Common;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Infrastructure.Persistence;

namespace QuanLyThuVien.Api.Services;

public sealed partial class DatabaseRestoreService(LibraryDbContext dbContext)
{
    private sealed record TablePlan(string Name, string Key, bool Identity, bool Upsert = false);

    private static readonly TablePlan[] InsertPlans =
    [
        new("TheLoai", "MaTheLoai", true),
        new("TacGia", "MaTacGia", true),
        new("Sach", "MaSach", true),
        new("Sach_TacGia", "MaSach", false),
        new("DocGia", "MaDocGia", true, true),
        new("NhanVien", "MaNhanVien", true, true),
        new("NhanVien_TrangThaiLichSu", "Id", true),
        new("CauHinhTienPhat", "Id", false),
        new("PhieuMuon", "MaPhieu", true),
        new("ChiTiet_PhieuMuon", "MaChiTiet", true),
        new("ChiTietTraSach", "MaLanTra", true),
        new("ThuTienPhat", "MaKhoanThu", true),
        new("YeuCauMuon", "MaYeuCau", true),
        new("YeuCauKhoaTaiKhoan", "MaYeuCau", true)
    ];

    private static readonly string[] DeleteOrder =
    [
        "YeuCauKhoaTaiKhoan", "YeuCauMuon", "ThuTienPhat", "ChiTietTraSach",
        "ChiTiet_PhieuMuon", "PhieuMuon", "Sach_TacGia", "NhanVien_TrangThaiLichSu",
        "Sach", "TacGia", "TheLoai", "CauHinhTienPhat"
    ];

    public async Task RestoreAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(bytes);
        var root = document.RootElement;
        if (!root.TryGetProperty("phienBan", out var version) || version.GetInt32() != 1
            || !root.TryGetProperty("bang", out var tables) || tables.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Tệp sao lưu không đúng định dạng hoặc không được hỗ trợ.");

        foreach (var plan in InsertPlans)
            if (!tables.TryGetProperty(plan.Name, out var value) || value.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException($"Tệp sao lưu thiếu bảng {plan.Name}.");

        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            foreach (var table in DeleteOrder)
                await ExecuteAsync(connection, transaction, $"DELETE FROM [dbo].[{table}]", cancellationToken);

            // Hồ sơ đang được tài khoản hiện tại tham chiếu phải được giữ lại để không làm hỏng đăng nhập.
            await ExecuteAsync(connection, transaction,
                "DELETE FROM [dbo].[DocGia] WHERE NOT EXISTS " +
                "(SELECT 1 FROM [dbo].[TaiKhoan] WHERE [TaiKhoan].[MaDocGia] = [DocGia].[MaDocGia])", cancellationToken);
            await ExecuteAsync(connection, transaction,
                "DELETE FROM [dbo].[NhanVien] WHERE NOT EXISTS " +
                "(SELECT 1 FROM [dbo].[TaiKhoan] WHERE [TaiKhoan].[MaNhanVien] = [NhanVien].[MaNhanVien])", cancellationToken);

            foreach (var plan in InsertPlans)
                await RestoreTableAsync(connection, transaction, plan, tables.GetProperty(plan.Name), cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task RestoreTableAsync(
        DbConnection connection, DbTransaction transaction, TablePlan plan, JsonElement rows,
        CancellationToken cancellationToken)
    {
        if (plan.Identity)
            await ExecuteAsync(connection, transaction, $"SET IDENTITY_INSERT [dbo].[{plan.Name}] ON", cancellationToken);
        try
        {
            foreach (var row in rows.EnumerateArray())
            {
                if (row.ValueKind != JsonValueKind.Object)
                    throw new InvalidDataException($"Dữ liệu bảng {plan.Name} không hợp lệ.");
                var properties = row.EnumerateObject().ToList();
                if (properties.Count == 0 || properties.Any(x => !SafeIdentifier().IsMatch(x.Name)))
                    throw new InvalidDataException($"Cột dữ liệu bảng {plan.Name} không hợp lệ.");

                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                var columns = properties.Select(x => $"[{x.Name}]").ToArray();
                var parameters = properties.Select((_, index) => $"@p{index}").ToArray();
                var insert = $"INSERT INTO [dbo].[{plan.Name}] ({string.Join(",", columns)}) VALUES ({string.Join(",", parameters)})";
                if (plan.Upsert)
                {
                    var keyIndex = properties.FindIndex(x => x.Name == plan.Key);
                    if (keyIndex < 0) throw new InvalidDataException($"Bảng {plan.Name} thiếu khóa {plan.Key}.");
                    var updates = properties.Select((property, index) => (property, index))
                        .Where(x => x.property.Name != plan.Key)
                        .Select(x => $"[{x.property.Name}] = @p{x.index}");
                    command.CommandText = $"UPDATE [dbo].[{plan.Name}] SET {string.Join(",", updates)} " +
                        $"WHERE [{plan.Key}] = @p{keyIndex}; IF @@ROWCOUNT = 0 BEGIN {insert}; END";
                }
                else command.CommandText = insert;

                for (var index = 0; index < properties.Count; index++)
                {
                    var parameter = command.CreateParameter();
                    parameter.ParameterName = parameters[index];
                    parameter.Value = ToDatabaseValue(properties[index].Value);
                    command.Parameters.Add(parameter);
                }
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        finally
        {
            if (plan.Identity)
                await ExecuteAsync(connection, transaction, $"SET IDENTITY_INSERT [dbo].[{plan.Name}] OFF", cancellationToken);
        }
    }

    private static object ToDatabaseValue(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => DBNull.Value,
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number when value.TryGetInt32(out var number) => number,
        JsonValueKind.Number when value.TryGetInt64(out var number) => number,
        JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
        JsonValueKind.Number => value.GetDouble(),
        JsonValueKind.String when value.TryGetGuid(out var guid) => guid,
        JsonValueKind.String when value.TryGetDateTime(out var dateTime) => dateTime,
        JsonValueKind.String => value.GetString() ?? string.Empty,
        _ => throw new InvalidDataException("Giá trị trong tệp sao lưu không hợp lệ.")
    };

    private static async Task ExecuteAsync(
        DbConnection connection, DbTransaction transaction, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex SafeIdentifier();
}
