# Hướng dẫn kiểm thử hệ thống quản lý thư viện

## 1. Khởi động môi trường

Mở PowerShell tại thư mục `HeThongQuanLyThuVien`:

```powershell
docker compose up -d --build
docker compose ps
Invoke-RestMethod http://localhost:5058/api/dev/ping
```

Kết quả đúng:

- `qltv-sqlserver` ở trạng thái `healthy`.
- `qltv-api` và `qltv-web` ở trạng thái `Up`.
- Ping trả về thông báo `API dang hoat dong`.

Nếu API bị dừng, xem lỗi bằng:

```powershell
docker compose logs --tail 150 api
```

Không chạy `docker compose down -v` nếu muốn giữ dữ liệu.

## 2. Chạy kiểm thử tự động

```powershell
dotnet build SourceCode/QuanLyThuVien.Api/QuanLyThuVien.Api.csproj -c Release --no-restore -m:1 -nr:false
dotnet build SourceCode/QuanLyThuVien.Desktop/QuanLyThuVien.Desktop.csproj -c Release --no-restore -m:1 -nr:false
dotnet test Tests/QuanLyThuVien.UnitTests/QuanLyThuVien.UnitTests.csproj -c Release --no-restore -m:1 -nr:false
```

Kết quả mong đợi: hai dự án build không có lỗi và toàn bộ unit test đạt.

## 3. Chạy ứng dụng WinForms

```powershell
dotnet run --project SourceCode/QuanLyThuVien.Desktop/QuanLyThuVien.Desktop.csproj
```

Đăng nhập bằng tài khoản Admin được cấu hình trong `.env`. Không đưa mật khẩu trong `.env` lên GitHub hoặc ảnh chụp màn hình.

## 4. Danh sách kiểm thử thủ công

### Giao diện đăng nhập

1. Mở màn hình đăng nhập Admin và Thủ thư.
2. Kiểm tra hai ô nhập cao khoảng 44–48 px, chữ không sát viền, có chữ gợi ý mờ khi ô còn trống.
3. Kiểm tra hai ô nhập và nút đăng nhập có cùng chiều rộng, thẳng mép trái/phải.
4. Thu nhỏ/phóng to cửa sổ và kiểm tra các điều khiển không chồng lên nhau.

### Phân quyền

1. Admin mở **Tài khoản**, chọn một tài khoản Thủ thư.
2. Chỉ cấp quyền **Xem**, đăng nhập lại bằng tài khoản đó.
3. Xác nhận xem được danh sách nhưng không thể thêm, sửa, xóa hoặc xuất.
4. Lần lượt cấp thêm **Thêm**, **Sửa**, **Xóa**, **Xuất dữ liệu** và đăng nhập lại sau mỗi lần đổi.
5. Xác nhận Độc giả không mở được Dashboard hoặc API quản trị.
6. Xác nhận hệ thống chỉ có ba vai trò: Admin, Thủ thư, Độc giả.

Kết quả đúng: API trả `403 Forbidden` khi tài khoản thiếu quyền, không chỉ ẩn nút trên giao diện.

### Quản lý tài khoản

1. Admin tạo một tài khoản Thủ thư thử nghiệm.
2. Chọn **Buộc đổi mật khẩu lần đầu**.
3. Đăng nhập tài khoản mới; hệ thống phải yêu cầu đổi mật khẩu trước khi vào chức năng khác.
4. Admin thử **Đặt lại mật khẩu**, sau đó đăng nhập bằng mật khẩu mới.
5. Thử khóa tài khoản: tài khoản bị khóa không đăng nhập được.
6. Mở khóa và xác nhận đăng nhập lại thành công.

### Nhật ký hoạt động

1. Thực hiện một thao tác sửa sách hoặc sửa tài khoản.
2. Admin mở **Nhật ký & Sao lưu**.
3. Tìm theo tên tài khoản hoặc tên thao tác.
4. Lọc theo kết quả thành công/thất bại.

Kết quả đúng: có thời gian, tài khoản, vai trò, thao tác, đường dẫn API, kết quả và địa chỉ IP.

### Sao lưu và khôi phục

1. Admin bấm **Tạo bản sao lưu JSON**.
2. Kiểm tra lịch sử xuất hiện bản ghi `Thành công`, có thời gian và kích thước.
3. Tải tệp và xác nhận tệp JSON mở được.
4. Tạo một thay đổi thử nghiệm không quan trọng.
5. Chọn đúng bản sao vừa tạo, bấm **Khôi phục** và xác nhận cảnh báo.
6. Kiểm tra thay đổi thử đã quay về trạng thái trong bản sao.
7. Kiểm tra lịch sử có thêm bản **Trước khôi phục**.

Nên sao lưu riêng trước khi thử trên dữ liệu thật. Không chỉnh sửa thủ công nội dung tệp JSON.

### Cấu hình thư viện

1. Admin ghi lại cấu hình hiện tại.
2. Thay đổi số sách tối đa, số ngày mượn, số lần gia hạn, số ngày mỗi lần gia hạn, ngưỡng quá hạn và hạn thẻ.
3. Thử nhập `0`, số âm hoặc giá trị vượt giới hạn; hệ thống phải từ chối.
4. Tạo phiếu mượn/gia hạn để kiểm tra quy định mới được áp dụng.
5. Khôi phục lại cấu hình ban đầu sau khi test.

### Báo cáo và xuất Excel

1. Mở **Báo cáo & Thống kê**.
2. Thử cả bốn báo cáo: đang mượn/quá hạn, sách mượn nhiều, tiền phạt, sách mất/hỏng.
3. Thay đổi khoảng ngày và kiểm tra bảng thay đổi tương ứng.
4. Nhập ngày bắt đầu sau ngày kết thúc; hệ thống phải báo lỗi.
5. Bấm **Xuất Excel**, lưu `.xlsx`, mở bằng Excel và kiểm tra tiêu đề, bộ lọc, dữ liệu tiếng Việt.
6. Đăng nhập Thủ thư không có quyền Xuất; nút xuất phải bị vô hiệu hóa.

### Thông báo cần xử lý

1. Tạo một yêu cầu mượn bằng tài khoản Độc giả.
2. Đăng nhập Thủ thư và mở **Tổng quan**; số yêu cầu chờ duyệt phải tăng.
3. Dùng một phiếu có hạn trả trong quá khứ; số phiếu quá hạn phải tăng.
4. Thủ thư gửi yêu cầu khóa tài khoản; Admin phải thấy yêu cầu khóa chờ duyệt.
5. Thủ thư không được thấy thông báo quản trị về yêu cầu khóa hoặc lỗi sao lưu.
6. Bấm **Làm mới** sau mỗi thay đổi.

## 5. Kiểm tra nhanh API bằng PowerShell

Kiểm tra endpoint công khai và bảo vệ đăng nhập:

```powershell
Invoke-RestMethod http://localhost:5058/api/dev/ping

try {
    Invoke-WebRequest http://localhost:5058/api/taikhoan -UseBasicParsing
} catch {
    [int]$_.Exception.Response.StatusCode
}
```

Kết quả mong đợi của lệnh thứ hai là `401`.

## 6. Mẫu ghi kết quả

| Chức năng | Dữ liệu thử | Kết quả mong đợi | Thực tế | Đạt/Lỗi |
| --- | --- | --- | --- | --- |
| Đăng nhập | Admin hợp lệ | Vào Dashboard |  |  |
| Phân quyền | Thủ thư chỉ có quyền Xem | Thêm/sửa/xóa/xuất bị chặn |  |  |
| Sao lưu | Tạo bản JSON | Có tệp và lịch sử thành công |  |  |
| Báo cáo | Khoảng ngày hợp lệ | Bảng và Excel đúng dữ liệu |  |  |

Khi gặp lỗi, lưu lại vai trò đang đăng nhập, bước thực hiện, thông báo lỗi, thời điểm và 100 dòng log API gần nhất.
