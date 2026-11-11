# Sơ đồ chức năng hệ thống quản lý thư viện

Hệ thống chỉ sử dụng ba vai trò: **Admin**, **Thủ thư** và **Độc giả**. Hệ thống không tạo vai trò “Nhân viên”; hồ sơ nhân viên (nếu có) được gắn với tài khoản Admin hoặc Thủ thư.

```mermaid
flowchart TB
    HT[Hệ thống quản lý thư viện]
    HT --> DN[Đăng nhập và đổi mật khẩu]
    HT --> AD[Admin]
    HT --> TT[Thủ thư]
    HT --> DG[Độc giả]

    DN --> D1[Khóa hoặc mở khóa tài khoản]
    DN --> D2[Buộc đổi mật khẩu lần đầu]
    DN --> D3[Kiểm tra quyền xem, thêm, sửa, xóa, xuất]

    AD --> A1[Quản lý tài khoản]
    AD --> A2[Phân quyền dữ liệu]
    AD --> A3[Nhật ký hoạt động]
    AD --> A4[Sao lưu, lịch sử và khôi phục]
    AD --> A5[Cấu hình thư viện]
    AD --> A6[Báo cáo và xuất Excel]
    AD --> A7[Thông báo cần xử lý]

    A1 --> A11[Tạo tài khoản]
    A1 --> A12[Đặt lại mật khẩu]
    A1 --> A13[Khóa hoặc mở khóa]
    A2 --> A21[Xem]
    A2 --> A22[Thêm]
    A2 --> A23[Sửa]
    A2 --> A24[Xóa]
    A2 --> A25[Xuất dữ liệu]
    A4 --> A41[Tạo bản sao JSON]
    A4 --> A42[Xem và tải lịch sử]
    A4 --> A43[Tự sao lưu trước khi khôi phục]
    A5 --> A51[Giới hạn số sách]
    A5 --> A52[Thời hạn mượn và gia hạn]
    A5 --> A53[Quá hạn, tiền phạt và hạn thẻ]
    A6 --> A61[Mượn, trả và quá hạn]
    A6 --> A62[Sách mất hoặc hư hỏng]
    A6 --> A63[Tiền phạt]
    A7 --> A71[Yêu cầu mượn chờ duyệt]
    A7 --> A72[Phiếu quá hạn]
    A7 --> A73[Yêu cầu khóa chờ duyệt]
    A7 --> A74[Lỗi sao lưu trong 7 ngày]

    TT --> T1[Quản lý sách và độc giả]
    TT --> T2[Mượn, trả và gia hạn]
    TT --> T3[Duyệt yêu cầu mượn]
    TT --> T4[Tìm kiếm và lọc dữ liệu]
    TT --> T5[Báo cáo theo quyền được cấp]
    TT --> T6[Xem thông báo mượn và quá hạn]
    TT --> T7[Gửi yêu cầu khóa tài khoản]

    DG --> G1[Tra cứu sách]
    DG --> G2[Gửi hoặc hủy yêu cầu mượn]
    DG --> G3[Xem lịch sử mượn trả của mình]
    DG --> G4[Quản lý hồ sơ và mật khẩu]
```

## Luồng sao lưu và khôi phục

```mermaid
flowchart LR
    A[Admin chọn khôi phục] --> B[Tạo bản sao an toàn trước khôi phục]
    B --> C{Sao lưu thành công?}
    C -- Không --> D[Ghi lỗi vào lịch sử và thông báo]
    C -- Có --> E[Kiểm tra tệp sao lưu JSON]
    E --> F[Khôi phục dữ liệu trong giao dịch]
    F --> G{Khôi phục thành công?}
    G -- Không --> H[Hoàn tác toàn bộ thay đổi]
    G -- Có --> I[Ghi người và thời điểm khôi phục]
```

## Kết quả kiểm tra chức năng

| Chức năng | Trạng thái | Nội dung đã có |
| --- | --- | --- |
| Phân quyền | Hoàn thành | Ba vai trò Admin/Thủ thư/Độc giả; quyền xem, thêm, sửa, xóa và xuất dữ liệu. |
| Quản lý tài khoản | Hoàn thành | Tạo, sửa, khóa/mở khóa, đặt lại mật khẩu và buộc đổi mật khẩu lần đầu. |
| Nhật ký hoạt động | Hoàn thành | Lưu tài khoản, vai trò, thao tác, đường dẫn API, kết quả, IP và thời gian. |
| Sao lưu và khôi phục | Hoàn thành | Tạo JSON, lịch sử kết quả, tải tệp, sao lưu an toàn và khôi phục giao dịch. |
| Cấu hình thư viện | Hoàn thành | Số sách tối đa, ngày mượn, số lần gia hạn, quá hạn, tiền phạt và hạn thẻ. |
| Báo cáo | Hoàn thành | Lọc thời gian; mượn/quá hạn, sách mượn nhiều, tiền phạt, mất/hỏng; xuất Excel `.xlsx`. |
| Thông báo cần xử lý | Hoàn thành | Yêu cầu mượn, phiếu quá hạn; Admin thấy thêm yêu cầu khóa và lỗi sao lưu. |

## Nguyên tắc phân quyền thông báo

- Thủ thư chỉ thấy các việc thuộc nghiệp vụ mượn/trả và quá hạn.
- Admin thấy toàn bộ thông báo, bao gồm yêu cầu khóa tài khoản và lỗi sao lưu.
- Độc giả không truy cập Dashboard quản trị; chỉ xem dữ liệu và yêu cầu của chính mình.
