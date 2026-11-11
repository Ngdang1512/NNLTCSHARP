<!-- README hiển thị ở trang chủ repo. Bản tương ứng trong thư mục mã nguồn: HeThongQuanLyThuVien/README.md (giữ đồng bộ nội dung). -->
<div align="center">
  <img src="HeThongQuanLyThuVien/docs/images/banner.svg" alt="Hệ thống Quản lý Thư viện — .NET 10, ASP.NET Core, WinForms, SQL Server 2022" width="100%" />
</div>

<h1 align="center">Hệ thống Quản lý Thư viện</h1>

<p align="center">
  Một <b>REST API</b> dùng chung, một <b>ứng dụng Desktop WinForms</b> cho quản trị/thủ thư<br/>
  và một <b>Web ASP.NET Core MVC</b> dành cho độc giả — tất cả trên cùng một cơ sở dữ liệu SQL Server.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-334155?style=flat-square&logo=dotnet&logoColor=white&labelColor=0F172A" alt=".NET 10" />
  <img src="https://img.shields.io/badge/ASP.NET_Core-Web_API-0F766E?style=flat-square&logo=dotnet&logoColor=white&labelColor=0F172A" alt="ASP.NET Core Web API" />
  <img src="https://img.shields.io/badge/Desktop-WinForms-0369A1?style=flat-square&logo=windows&logoColor=white&labelColor=0F172A" alt="WinForms" />
  <img src="https://img.shields.io/badge/EF_Core-10-047857?style=flat-square&logo=dotnet&logoColor=white&labelColor=0F172A" alt="EF Core 10" />
  <img src="https://img.shields.io/badge/SQL_Server-2022-B91C1C?style=flat-square&logo=microsoftsqlserver&logoColor=white&labelColor=0F172A" alt="SQL Server 2022" />
  <img src="https://img.shields.io/badge/Docker-Compose-1D4ED8?style=flat-square&logo=docker&logoColor=white&labelColor=0F172A" alt="Docker Compose" />
  <img src="https://img.shields.io/badge/tests-39_passed-15803D?style=flat-square&labelColor=0F172A" alt="39 tests passed" />
</p>

<p align="center">
  <img src="https://img.shields.io/badge/16-tables-475569?style=flat-square&labelColor=0F172A" alt="16 tables" />
  <img src="https://img.shields.io/badge/78-endpoints-0F766E?style=flat-square&labelColor=0F172A" alt="78 endpoints" />
  <img src="https://img.shields.io/badge/3-roles-B45309?style=flat-square&labelColor=0F172A" alt="3 roles" />
  <img src="https://img.shields.io/badge/1-solution-1E293B?style=flat-square&labelColor=0F172A" alt="1 solution" />
</p>

<p align="center">
  <a href="#tổng-quan"><b>Tổng quan</b></a> ·
  <a href="#giao-diện-thực-tế"><b>Giao diện</b></a> ·
  <a href="#kiến-trúc-hệ-thống"><b>Kiến trúc</b></a> ·
  <a href="#tính-năng-theo-vai-trò"><b>Tính năng</b></a> ·
  <a href="#chạy-nhanh"><b>Chạy nhanh</b></a> ·
  <a href="#bề-mặt-api"><b>API</b></a> ·
  <a href="#tài-liệu"><b>Tài liệu</b></a>
</p>

---

## Tổng quan

Đồ án xây dựng một hệ thống thư viện hoàn chỉnh theo mô hình **một backend — nhiều client**:

| Thành phần | Đối tượng | Công nghệ | Cổng |
|---|---|---|---|
| **REST API** | Desktop + Web | ASP.NET Core Web API, EF Core 10 | `5058` |
| **Desktop** | Quản trị viên, Thủ thư | WinForms (`net10.0-windows`) | — |
| **Web** | Độc giả | ASP.NET Core MVC | `5109` |
| **Database** | Toàn hệ thống | SQL Server 2022 Developer (Docker) | `14333` |

**Điểm nổi bật**

- Phân quyền ba vai trò rõ ràng: `ADMIN`, `THU_THU`, `DOC_GIA`.
- Nghiệp vụ mượn trả trọn vòng đời: đặt mượn → duyệt → lập phiếu → gia hạn → trả → tính và thu tiền phạt.
- Xác thực bằng **opaque bearer token** lưu trong `TaiKhoan_Session`; Web dùng cookie `HttpOnly`.
- Rate limit đăng nhập **10 lần/phút/IP**, đăng ký **5 lần/phút/IP**.
- 39 unit test cho các quy tắc nghiệp vụ quan trọng.
- Docker Compose dựng đủ SQL Server + API + Web chỉ với một lệnh.

> Không có mật khẩu demo nào được lưu trong repo. Xem [Tài khoản & cấu hình](#tài-khoản--cấu-hình).

---

## Giao diện thực tế

<p align="center">
  <img src="HeThongQuanLyThuVien/docs/images/web-trang-chu.png" alt="Trang chủ Web dành cho độc giả" width="92%" />
  <br/>
  <sub><b>Web độc giả</b> — trang chủ với sách nổi bật, thể loại và cảnh báo sách sắp đến hạn / quá hạn.</sub>
</p>

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="HeThongQuanLyThuVien/docs/images/web-danh-muc-sach.png" alt="Danh mục sách trên Web" width="100%" />
      <br/>
      <sub><b>Web · Danh mục sách</b><br/>Tìm kiếm, lọc thể loại, gợi ý và tình trạng còn bản.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="HeThongQuanLyThuVien/docs/images/web-dang-nhap.png" alt="Đăng nhập độc giả trên Web" width="100%" />
      <br/>
      <sub><b>Web · Đăng nhập</b><br/>Chỉ tài khoản <code>DOC_GIA</code> được đăng nhập.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="HeThongQuanLyThuVien/docs/images/desktop-admin-dashboard.png" alt="Desktop dashboard quản trị viên" width="100%" />
      <br/>
      <sub><b>Desktop · Quản trị viên</b><br/>Dashboard tổng quan, báo cáo và quản trị hệ thống.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="HeThongQuanLyThuVien/docs/images/desktop-thu-thu-kho-sach.png" alt="Desktop kho sách của thủ thư" width="100%" />
      <br/>
      <sub><b>Desktop · Thủ thư</b><br/>Quản lý kho sách, danh mục và nghiệp vụ mượn trả.</sub>
    </td>
  </tr>
</table>

<p align="center">
  <sub>Ảnh chụp trực tiếp từ API, Web và Desktop đang chạy với bộ dữ liệu demo.</sub>
</p>

---

## Kiến trúc hệ thống

```mermaid
flowchart LR
    subgraph NGUOIDUNG["Người dùng"]
        direction TB
        DG["Độc giả<br/>Trình duyệt"]
        NV["Quản trị viên / Thủ thư<br/>Windows Desktop"]
    end

    subgraph UNGDUNG["Ứng dụng"]
        direction TB
        WEB["QuanLyThuVien.Web<br/>ASP.NET Core MVC · 5109"]
        API["QuanLyThuVien.Api<br/>ASP.NET Core Web API · 5058"]
    end

    DB[("SQL Server 2022<br/>QuanLyThuVienDB · 14333")]

    DG -->|"HTTP"| WEB
    NV -->|"REST + Bearer"| API
    WEB -->|"REST + Bearer<br/>cookie HttpOnly"| API
    API -->|"EF Core 10"| DB
```

<details>
<summary><b>Xem kiến trúc phân lớp (Clean Architecture)</b></summary>

```mermaid
flowchart TB
    subgraph Presentation["Presentation"]
        Desktop["QuanLyThuVien.Desktop<br/>WinForms"]
        Web["QuanLyThuVien.Web<br/>ASP.NET Core MVC"]
    end

    Api["QuanLyThuVien.Api<br/>Controllers · Auth · Rate limiting"]

    subgraph Core["Core"]
        Application["QuanLyThuVien.Application<br/>DTO · Interface · Service · Policy"]
        Domain["QuanLyThuVien.Domain<br/>Entity · Enum · Exception"]
        Application --> Domain
    end

    Infrastructure["QuanLyThuVien.Infrastructure<br/>EF Core · Repository · SQL schema"]
    Sql[("SQL Server 2022")]

    Desktop --> Api
    Web --> Api
    Api --> Application
    Infrastructure -.->|"implements"| Application
    Infrastructure --> Sql
```

</details>

### Luồng nghiệp vụ mượn sách

```mermaid
sequenceDiagram
    autonumber
    actor DG as Độc giả
    participant W as Web
    participant API as REST API
    participant DB as SQL Server
    actor TT as Thủ thư

    DG->>W: Tìm sách và gửi yêu cầu mượn
    W->>API: POST /api/yeucau
    API->>DB: Lưu YeuCauMuon (Chờ duyệt)
    TT->>API: POST /api/yeucau/{id}/duyet
    API->>DB: Tạo PhieuMuon + ChiTiet_PhieuMuon (14 ngày)
    API-->>TT: Phiếu mượn đã tạo
    TT->>API: PATCH /api/muontra/{id}/chi-tiet/{detailId}/tra
    API->>DB: Ghi ChiTietTraSach + tiền phạt
    DG->>W: Xem lịch sử mượn và tiền phạt
    W->>API: GET /api/muontra/me
```

### Mô hình dữ liệu

16 bảng, quan hệ chính:

```mermaid
erDiagram
    NHANVIEN |o--o{ TAIKHOAN : "sở hữu"
    DOCGIA |o--o{ TAIKHOAN : "sở hữu"
    TAIKHOAN ||--o{ TAIKHOAN_SESSION : "phiên đăng nhập"
    TAIKHOAN ||--o{ YEUCAUKHOATAIKHOAN : "bị yêu cầu khóa"
    NHANVIEN ||--o{ YEUCAUKHOATAIKHOAN : "gửi yêu cầu"
    NHANVIEN ||--o{ NHANVIEN_TRANGTHAILICHSU : "lịch sử trạng thái"

    THELOAI ||--o{ SACH : "phân loại"
    SACH ||--o{ SACH_TACGIA : "có"
    TACGIA ||--o{ SACH_TACGIA : "viết"

    DOCGIA ||--o{ PHIEUMUON : "mượn"
    PHIEUMUON ||--o{ CHITIET_PHIEUMUON : "gồm"
    SACH ||--o{ CHITIET_PHIEUMUON : "được mượn"
    CHITIET_PHIEUMUON ||--o{ CHITIETTRASACH : "trả"
    CHITIETTRASACH ||--o{ THUTIENPHAT : "phát sinh"

    DOCGIA ||--o{ YEUCAUMUON : "gửi"
    SACH ||--o{ YEUCAUMUON : "được đặt"
    PHIEUMUON |o--o| YEUCAUMUON : "kết quả duyệt"

    CAUHINHTIENPHAT {
        tinyint Id
        decimal MucPhatMoiNgay
    }
```

<details>
<summary><b>Xem vai trò của 16 bảng</b></summary>

| Nhóm | Bảng |
|---|---|
| Tài khoản & phân quyền | `TaiKhoan`, `TaiKhoan_Session`, `NhanVien`, `NhanVien_TrangThaiLichSu`, `DocGia` |
| Danh mục sách | `Sach`, `TheLoai`, `TacGia`, `Sach_TacGia` |
| Mượn trả & tiền phạt | `PhieuMuon`, `ChiTiet_PhieuMuon`, `ChiTietTraSach`, `ThuTienPhat`, `CauHinhTienPhat` |
| Yêu cầu nghiệp vụ | `YeuCauMuon`, `YeuCauKhoaTaiKhoan` |

</details>

---

## Tính năng theo vai trò

<table>
  <tr>
    <th width="33%">Quản trị viên <code>ADMIN</code></th>
    <th width="33%">Thủ thư <code>THU_THU</code></th>
    <th width="34%">Độc giả <code>DOC_GIA</code></th>
  </tr>
  <tr valign="top">
    <td>
      <ul>
        <li>Dashboard tổng quan toàn hệ thống</li>
        <li>Báo cáo lượt mượn và tiền phạt</li>
        <li>Quản lý nhân viên, tài khoản</li>
        <li>Duyệt / từ chối yêu cầu khóa tài khoản</li>
        <li>Cấu hình mức phạt</li>
        <li>Toàn quyền nghiệp vụ thủ thư</li>
      </ul>
    </td>
    <td>
      <ul>
        <li>Quản lý kho sách, thể loại, tác giả</li>
        <li>Quản lý độc giả và thẻ thư viện</li>
        <li>Lập phiếu mượn, nhận trả sách</li>
        <li>Duyệt yêu cầu mượn trực tuyến</li>
        <li>Gia hạn phiếu mượn</li>
        <li>Tính, điều chỉnh và thu tiền phạt</li>
        <li>Gửi yêu cầu khóa tài khoản</li>
      </ul>
    </td>
    <td>
      <ul>
        <li>Tra cứu và tìm kiếm sách có gợi ý</li>
        <li>Xem chi tiết, tình trạng còn bản</li>
        <li>Đặt mượn trực tuyến, hủy yêu cầu</li>
        <li>Xem lịch sử mượn và tiền phạt</li>
        <li>Tự đăng ký thẻ độc giả</li>
        <li>Quản lý hồ sơ cá nhân</li>
        <li>Giao diện responsive</li>
      </ul>
    </td>
  </tr>
</table>

### Quy tắc nghiệp vụ đáng chú ý

- **Phiếu mượn 14 ngày** kể từ ngày duyệt yêu cầu.
- **Gia hạn tối đa 2 lần**, mỗi lần cộng **7 ngày**; chỉ áp dụng khi phiếu chưa quá hạn, còn sách chưa trả và không còn nợ phạt.
- Mỗi độc giả chỉ có **một yêu cầu chờ duyệt** cho một đầu sách.
- Duyệt lại yêu cầu đã duyệt là **idempotent** — không sinh phiếu thứ hai.
- Khóa tài khoản phải qua **Admin duyệt**; khi duyệt sẽ khóa thẻ và thu hồi mọi phiên đăng nhập.
- Tự đăng ký độc giả tạo thẻ và tài khoản `Hoạt động` trong **một transaction**.

```mermaid
stateDiagram-v2
    [*] --> ChoDuyet: Độc giả gửi yêu cầu
    ChoDuyet --> DaDuyet: Thủ thư duyệt
    ChoDuyet --> TuChoi: Thủ thư từ chối
    ChoDuyet --> DaHuy: Độc giả hủy
    DaDuyet --> [*]: Sinh phiếu mượn 14 ngày
    TuChoi --> [*]
    DaHuy --> [*]
```

---

## Chạy nhanh

### Yêu cầu

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (hoặc Docker Engine + Compose)
- Windows để chạy Desktop WinForms

### Cách 1 — Docker Compose (khuyến nghị)

```bash
git clone https://github.com/Ngdang1512/NNLTCSHARP.git
cd NNLTCSHARP/HeThongQuanLyThuVien
cp .env.example .env
# Điền MSSQL_SA_PASSWORD và BOOTSTRAP_ADMIN_PASSWORD trong .env
docker compose up -d --build
docker compose ps
```

Windows PowerShell:

```powershell
Copy-Item .env.example .env
docker compose up -d --build
```

Compose dựng đủ các thành phần:

| Service | Địa chỉ | Ghi chú |
|---|---|---|
| `qltv-sqlserver` | `127.0.0.1:14333` | SQL Server 2022 Developer |
| `qltv-api` | http://localhost:5058 | REST API |
| `qltv-web` | http://localhost:5109 | Web độc giả |
| `qltv-db-init` | chạy một lần | Tạo database, schema và dữ liệu mẫu nếu DB còn trống |

```bash
docker compose logs -f api web db-init   # xem log
docker compose down                      # dừng, giữ nguyên dữ liệu
```

> **Không** dùng `docker compose down -v` nếu muốn giữ database.

### Cách 2 — Chạy từ source để debug

```bash
cd NNLTCSHARP/HeThongQuanLyThuVien
cp .env.example .env
docker compose up -d sqlserver
docker compose up db-init
dotnet build QuanLyThuVien.slnx
```

Cấu hình connection string và Admin đầu tiên bằng user-secrets (không ghi mật khẩu vào repo):

```bash
dotnet user-secrets set "ConnectionStrings:LibraryDb" \
  "Server=127.0.0.1,14333;Database=QuanLyThuVienDB;User Id=sa;Password=<MAT_KHAU_SA>;Encrypt=True;TrustServerCertificate=True" \
  --project SourceCode/QuanLyThuVien.Api/QuanLyThuVien.Api.csproj

dotnet user-secrets set "Authentication:BootstrapAdmin:UserName" "<TEN_ADMIN>" \
  --project SourceCode/QuanLyThuVien.Api/QuanLyThuVien.Api.csproj
dotnet user-secrets set "Authentication:BootstrapAdmin:Password" "<MAT_KHAU_MANH>" \
  --project SourceCode/QuanLyThuVien.Api/QuanLyThuVien.Api.csproj
dotnet user-secrets set "Authentication:BootstrapAdmin:DisplayName" "Quản trị viên" \
  --project SourceCode/QuanLyThuVien.Api/QuanLyThuVien.Api.csproj
```

Chạy API trước, Web sau (mỗi tiến trình một terminal):

```bash
dotnet run --project SourceCode/QuanLyThuVien.Api/QuanLyThuVien.Api.csproj --launch-profile http
dotnet run --project SourceCode/QuanLyThuVien.Web/QuanLyThuVien.Web.csproj --launch-profile http
```

Desktop (chỉ Windows, cần API đang chạy):

```powershell
dotnet run --project SourceCode\QuanLyThuVien.Desktop\QuanLyThuVien.Desktop.csproj
```

Trên macOS/Linux vẫn build-check được toàn solution nhờ `Directory.Build.props`, nhưng không chạy được WinForms. Xem [`docs/TESTING_ON_MACOS.md`](HeThongQuanLyThuVien/docs/TESTING_ON_MACOS.md) để test nghiệp vụ bằng script.

### Kiểm thử

```bash
# Chạy từ thư mục gốc repo
dotnet test HeThongQuanLyThuVien/Tests/QuanLyThuVien.UnitTests/QuanLyThuVien.UnitTests.csproj
```

```
Passed! - Failed: 0, Passed: 39, Skipped: 0, Total: 39
```

---

## Tài khoản & cấu hình

Repo **không chứa mật khẩu**. Tài khoản được tạo theo một trong ba cách:

| Vai trò | Cách tạo | Biến / màn hình |
|---|---|---|
| Quản trị viên đầu tiên | API tự tạo khi DB chưa có Admin | `BOOTSTRAP_ADMIN_USERNAME`, `BOOTSTRAP_ADMIN_PASSWORD` trong `.env` hoặc `Authentication:BootstrapAdmin:*` trong user-secrets |
| Thủ thư | Admin tạo trong Desktop | Màn hình **Nhân viên / Tài khoản** |
| Độc giả | Tự đăng ký trên Web | `/dang-ky` |

Mẫu ghi chú tài khoản demo: [`docs/DEMO_ACCOUNTS.example.md`](HeThongQuanLyThuVien/docs/DEMO_ACCOUNTS.example.md).<br/>
Thông tin thật đặt trong `HeThongQuanLyThuVien/docs/DEMO_ACCOUNTS.local.md` (đã gitignore).

Chính sách mật khẩu: **tối thiểu 12 ký tự**, đủ 4 nhóm (chữ hoa, chữ thường, chữ số, ký tự đặc biệt).

---

## Bề mặt API

**78 endpoint** trong 12 nhóm, xác thực bằng `Authorization: Bearer <accessToken>`:

| Nhóm | Tiền tố | Endpoint | Quyền chính |
|---|---|---:|---|
| Xác thực | `/api/auth` | 5 | ANON + đã đăng nhập |
| Sách | `/api/sach` | 7 | ANON đọc, Staff ghi |
| Thể loại | `/api/theloai` | 6 | ANON đọc, Staff ghi |
| Tác giả | `/api/tacgia` | 6 | ANON đọc, Staff ghi |
| Độc giả | `/api/docgia` | 6 | Reader tự xem, Staff quản lý |
| Mượn trả | `/api/muontra` | 16 | Reader xem của mình, Staff nghiệp vụ |
| Yêu cầu mượn | `/api/yeucau` | 8 | Reader gửi/hủy, Staff duyệt |
| Yêu cầu khóa | `/api/yeucau-khoa` | 7 | Thủ thư gửi, Admin duyệt |
| Nhân viên | `/api/nhanvien` | 6 | Admin |
| Tài khoản | `/api/taikhoan` | 6 | Admin |
| Dashboard | `/api/dashboard` | 2 | Staff |
| Báo cáo | `/api/baocao` | 3 | Staff |

Ví dụ đăng nhập và gọi API:

```bash
curl -X POST http://localhost:5058/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"tenDangNhap":"<TEN_DANG_NHAP>","matKhau":"<MAT_KHAU>"}'

curl http://localhost:5058/api/sach
curl http://localhost:5058/api/muontra/me \
  -H "Authorization: Bearer <ACCESS_TOKEN>"
```

Xem ma trận đầy đủ tại [`docs/MODULE_MAP.md`](HeThongQuanLyThuVien/docs/MODULE_MAP.md).

### Bảo mật

- Mật khẩu băm bằng **ASP.NET Core Identity PasswordHasher** (PBKDF2, salt riêng cho từng tài khoản).
- Token là **opaque bearer**, lưu trong `TaiKhoan_Session`; logout hoặc khóa tài khoản sẽ thu hồi phiên.
- Web lưu token trong **cookie `HttpOnly`**, không expose ra JavaScript.
- Phân quyền theo vai trò ở cấp controller/action; tài khoản không phải `DOC_GIA` bị chặn ngay trên Web.
- Rate limit đăng nhập **10 lần/phút/IP**, đăng ký **5 lần/phút/IP**.
- Không commit `.env`, user-secrets hay mật khẩu demo.

---

## Cấu trúc dự án

```text
HeThongQuanLyThuVien/
├── QuanLyThuVien.slnx               # solution duy nhất
├── docker-compose.yml                # SQL Server + API + Web + db-init
├── Directory.Build.props             # build WinForms trên macOS/Linux
├── Database/
│   ├── AllTablesAndDemoData.sql      # schema + dữ liệu mẫu
│   └── seeds/                        # seeder C# opt-in
├── docs/                             # setup, module map, hình ảnh
├── SourceCode/
│   ├── QuanLyThuVien.Domain          # entity, enum, exception
│   ├── QuanLyThuVien.Application     # DTO, interface, service, policy
│   ├── QuanLyThuVien.Infrastructure  # DbContext, repository, SQL schema
│   ├── QuanLyThuVien.Api             # 78 endpoint, bearer auth, rate limit
│   ├── QuanLyThuVien.Desktop         # WinForms cho Admin + Thủ thư
│   └── QuanLyThuVien.Web             # MVC cho độc giả
└── Tests/
    ├── QuanLyThuVien.UnitTests       # 39 test
    └── QuanLyThuVien.IntegrationTests
```

Thư mục `_archive/` ở gốc repo chứa bản Desktop cũ và script SQL ban đầu, chỉ để tham khảo và **không** nằm trong solution.

### Dữ liệu mẫu

Bộ demo có **35 đầu sách** thuộc **7 thể loại**, mỗi thể loại 5 đầu sách với số bản lần lượt **1, 2, 3, 4, 5**. Script còn giữ các ca kiểm thử: sách còn 1 bản, hết bản, nhiều tác giả và sách đã ẩn.

### Hướng phát triển

- Đổi mật khẩu ngay trên Web độc giả.
- Nút gia hạn phiếu mượn trực tuyến cho độc giả.
- Xuất báo cáo PDF/Excel từ Desktop.
- GitHub Actions chạy build và test tự động cho mỗi pull request.

---

## Tài liệu

| Tài liệu | Nội dung |
|---|---|
| [`docs/SETUP_GUIDE.md`](HeThongQuanLyThuVien/docs/SETUP_GUIDE.md) | Cài đặt database, API, bootstrap Admin, xử lý lỗi |
| [`docs/MODULE_MAP.md`](HeThongQuanLyThuVien/docs/MODULE_MAP.md) | Vai trò, trạng thái, ma trận 78 endpoint, route Web |
| [`docs/RUN_SERVERS.md`](HeThongQuanLyThuVien/docs/RUN_SERVERS.md) | Chạy lại API + Web hằng ngày trên macOS/Windows |
| [`docs/PC_HANDOFF.md`](HeThongQuanLyThuVien/docs/PC_HANDOFF.md) | Checklist chuyển sang PC Windows để chạy Desktop + Web |
| [`docs/TESTING_ON_MACOS.md`](HeThongQuanLyThuVien/docs/TESTING_ON_MACOS.md) | Test nghiệp vụ Admin/Thủ thư trên macOS |
| [`docs/DATABASE_CONNECTION_AND_SEED_REPORT.md`](HeThongQuanLyThuVien/docs/DATABASE_CONNECTION_AND_SEED_REPORT.md) | Báo cáo kết nối database và seed dữ liệu |
| [`docs/DEMO_ACCOUNTS.example.md`](HeThongQuanLyThuVien/docs/DEMO_ACCOUNTS.example.md) | Mẫu ghi chú tài khoản demo (không chứa mật khẩu thật) |

---

<div align="center">
  <sub>
    <b>Đồ án môn Ngôn ngữ lập trình C# — 2026</b><br/>
    ASP.NET Core 10 · WinForms · EF Core 10 · SQL Server 2022 · Docker · xUnit
  </sub>
</div>
