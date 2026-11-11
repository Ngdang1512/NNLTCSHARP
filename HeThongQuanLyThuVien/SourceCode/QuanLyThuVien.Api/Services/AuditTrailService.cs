using System.Text.Json;
using QuanLyThuVien.Application.DTOs;

namespace QuanLyThuVien.Api.Services;

public sealed class AuditTrailService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _filePath;

    public AuditTrailService(IWebHostEnvironment environment)
    {
        var dataDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dataDirectory);
        _filePath = Path.Combine(dataDirectory, "audit-log.jsonl");
    }

    public async Task AppendAsync(AuditLogDto entry, CancellationToken cancellationToken)
    {
        var line = JsonSerializer.Serialize(entry, JsonOptions) + Environment.NewLine;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(_filePath, line, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<AuditLogDto>> SearchAsync(
        string? search, bool? succeeded, DateTime? fromUtc, DateTime? toUtc, int take, CancellationToken cancellationToken)
    {
        take = Math.Clamp(take, 1, 500);
        await _gate.WaitAsync(cancellationToken);
        string[] lines;
        try
        {
            if (!File.Exists(_filePath)) return [];
            lines = await File.ReadAllLinesAsync(_filePath, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }

        var keyword = search?.Trim();
        var result = new List<AuditLogDto>(Math.Min(take, lines.Length));
        for (var index = lines.Length - 1; index >= 0 && result.Count < take; index--)
        {
            if (string.IsNullOrWhiteSpace(lines[index])) continue;
            AuditLogDto? entry;
            try { entry = JsonSerializer.Deserialize<AuditLogDto>(lines[index], JsonOptions); }
            catch (JsonException) { continue; }
            if (entry is null || succeeded.HasValue && entry.ThanhCong != succeeded.Value) continue;
            if (fromUtc.HasValue && entry.ThoiGianUtc < fromUtc.Value) continue;
            if (toUtc.HasValue && entry.ThoiGianUtc > toUtc.Value) continue;
            if (!string.IsNullOrWhiteSpace(keyword)
                && !Contains(entry.TenDangNhap, keyword)
                && !Contains(entry.VaiTro, keyword)
                && !Contains(entry.HanhDong, keyword)
                && !Contains(entry.DuongDan, keyword)) continue;
            result.Add(entry);
        }
        return result;
    }

    private static bool Contains(string? value, string keyword) =>
        value?.Contains(keyword, StringComparison.CurrentCultureIgnoreCase) == true;
}
