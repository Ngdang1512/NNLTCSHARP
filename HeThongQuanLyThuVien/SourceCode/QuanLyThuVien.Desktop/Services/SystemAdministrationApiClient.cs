using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuanLyThuVien.Application.DTOs;

namespace QuanLyThuVien.Desktop.Services;

internal sealed class SystemAdministrationApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<AuditLogDto>> SearchAuditAsync(
        string? search, bool? succeeded, CancellationToken cancellationToken)
    {
        var query = new List<string> { "take=300" };
        if (!string.IsNullOrWhiteSpace(search))
            query.Add("search=" + Uri.EscapeDataString(search.Trim()));
        if (succeeded.HasValue)
            query.Add("thanhCong=" + succeeded.Value.ToString().ToLowerInvariant());
        using var response = await ApiSession.Client.GetAsync(
            "api/quan-tri-he-thong/nhat-ky?" + string.Join("&", query), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<AuditLogDto>>(Json, cancellationToken) ?? [];
    }

    public async Task<byte[]> CreateBackupAsync(CancellationToken cancellationToken)
    {
        using var response = await ApiSession.Client.PostAsync(
            "api/quan-tri-he-thong/sao-luu", content: null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BackupHistoryDto>> GetBackupHistoryAsync(CancellationToken cancellationToken)
    {
        using var response = await ApiSession.Client.GetAsync("api/quan-tri-he-thong/sao-luu", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<BackupHistoryDto>>(Json, cancellationToken) ?? [];
    }

    public async Task<byte[]> DownloadBackupAsync(Guid id, CancellationToken cancellationToken)
    {
        using var response = await ApiSession.Client.GetAsync(
            $"api/quan-tri-he-thong/sao-luu/{id:D}/tep", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task<RestoreBackupResultDto> RestoreBackupAsync(Guid id, CancellationToken cancellationToken)
    {
        using var response = await ApiSession.Client.PostAsync(
            $"api/quan-tri-he-thong/sao-luu/{id:D}/khoi-phuc", content: null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<RestoreBackupResultDto>(Json, cancellationToken)
            ?? throw new InvalidOperationException("API không trả về kết quả khôi phục.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => "Chỉ Admin được xem nhật ký và tạo bản sao lưu.",
            HttpStatusCode.NotFound => "API đang chạy phiên bản cũ, chưa có chức năng Nhật ký & Sao lưu. " +
                                       "Hãy dựng lại và khởi động lại API.",
            _ => $"API trả về lỗi {(int)response.StatusCode}."
        };
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.TryGetProperty("title", out var title)
                    && title.ValueKind == JsonValueKind.String)
                    message = title.GetString() ?? message;
                if (document.RootElement.TryGetProperty("detail", out var detail)
                    && detail.ValueKind == JsonValueKind.String)
                    message = detail.GetString() ?? message;
            }
            catch (JsonException) { }
        }
        throw new HttpRequestException(message, null, response.StatusCode);
    }
}
