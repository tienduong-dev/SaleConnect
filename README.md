# SaleConnect – Hệ thống quản lý quan hệ khách hàng (CRM)

SaleConnect giúp đội kinh doanh quản lý toàn bộ quá trình bán hàng:
**Khách hàng tiềm năng → Chăm sóc → Khách hàng → Cơ hội bán hàng → Thành công / Thất bại → Báo cáo.**

Kiến trúc tham khảo dự án mẫu [eShopOnWeb](https://github.com/NimblePros/eShopOnWeb) của Microsoft.

## Công nghệ
- ASP.NET Core 8 MVC, C# 12
- Entity Framework Core 8 + SQL Server
- ASP.NET Core Identity (đăng nhập, phân quyền theo vai trò)
- ASP.NET Core Web API + JWT Bearer, Swagger (Swashbuckle)
- Bootstrap 5, Bootstrap Icons, Chart.js
- ClosedXML (xuất Excel), BackgroundService + System.Net.Mail (email nhắc lịch)
- xUnit (kiểm thử nghiệp vụ)

## Chức năng
| Nhóm | Chức năng |
|---|---|
| Tài khoản | Đăng nhập, khoá tài khoản sau 5 lần sai, 3 vai trò: Quản trị viên / Trưởng phòng / Nhân viên |
| Khách hàng tiềm năng | Thêm, sửa, xoá, tìm kiếm, lọc, phân trang, phân công, đổi trạng thái, **chuyển thành khách hàng** |
| Khách hàng | Doanh nghiệp/cá nhân, nhiều người liên hệ (1 người liên hệ chính), lịch sử giao dịch |
| Cơ hội bán hàng | **Bảng Kanban kéo thả** theo 6 giai đoạn, đánh dấu thành công/thất bại (bắt buộc lý do), mở lại |
| Hoạt động | Ghi cuộc gọi, email, buổi gặp, ghi chú, lịch hẹn; danh sách việc quá hạn |
| Sản phẩm & dịch vụ | Bảng giá có mã, đơn vị, đơn giá; ngừng kinh doanh thay vì xoá |
| Báo giá | Lập từ cơ hội, nhiều dòng hàng, chiết khấu, thuế GTGT, số tiền bằng chữ, **in / lưu PDF**; gửi khách tự chuyển cơ hội sang "Gửi báo giá", khách đồng ý tự chuyển cơ hội sang Thành công |
| Tổng quan | Lead mới, doanh số tháng, giá trị phễu, tỉ lệ thắng, biểu đồ 6 tháng, việc sắp tới |
| Xuất Excel | Lead, khách hàng, cơ hội ra file .xlsx theo bộ lọc đang xem, đúng phạm vi quyền |
| Nhắc lịch qua email | Tiến trình chạy nền gửi email trước giờ hẹn 60 phút, mỗi lịch nhắc một lần |
| Web API | REST API có JWT cho lead, khách hàng, cơ hội (Kanban), báo giá; tài liệu Swagger; lỗi trả về dạng ProblemDetails |
| Phân quyền dữ liệu | Nhân viên chỉ xem dữ liệu của mình; Trưởng phòng và Quản trị xem toàn đội |

## Cấu trúc solution
```
SaleConnect.sln
├── src/SaleConnect.Core            Nghiệp vụ – không phụ thuộc thư viện ngoài
│   ├── Entities                    Lead, Customer, Contact, Deal, Activity (chứa quy tắc nghiệp vụ)
│   ├── Enums                       Trạng thái, nguồn, giai đoạn... (tên tiếng Việt qua [Display])
│   ├── Interfaces                  IRepository<T>, IAggregateRoot
│   ├── Specifications              Specification pattern tự viết: LeadFilterSpec, DealsBoardSpec...
│   ├── Services                    LeadConversionService, QuoteService (số báo giá tự tăng)
│   └── Utilities                   MoneyToWords (đọc số tiền bằng chữ)
├── src/SaleConnect.Infrastructure  Truy cập dữ liệu
│   ├── Email                       SmtpEmailSender (gửi SMTP hoặc lưu file .eml)
│   ├── Reminders                   ActivityReminderService (BackgroundService nhắc lịch)
│   ├── Data                        AppDbContext, cấu hình bảng (Fluent API), EfRepository,
│   │                               SpecificationEvaluator, DataSeeder (dữ liệu mẫu)
│   └── Identity                    ApplicationUser, Việt hoá lỗi Identity
├── src/SaleConnect.PublicApi       REST API + JWT + Swagger (dùng chung Core và Infrastructure)
│   ├── Auth                        TokenService (tạo JWT), ApiCurrentUser
│   ├── Controllers, Dtos           Auth, Leads, Customers, Deals, Quotes
│   └── SaleConnect.PublicApi.http  Các yêu cầu mẫu để thử ngay trong Visual Studio
├── src/SaleConnect.Web             Giao diện MVC
│   ├── Controllers, ViewModels, Views
│   ├── Services                    CurrentUser (phân quyền dữ liệu), DashboardService
│   └── Infrastructure              DomainExceptionFilter, thông báo, định dạng tiền/ngày
└── tests/SaleConnect.UnitTests     Kiểm thử quy tắc nghiệp vụ
```

Chiều phụ thuộc: `Web → Infrastructure → Core` và `PublicApi → Infrastructure → Core`. Core không biết gì về EF Core hay ASP.NET.

## Cách chạy
Yêu cầu: .NET 8 SDK, SQL Server (Express), Visual Studio 2022.

1. Mở `src/SaleConnect.Web/appsettings.json`, kiểm tra chuỗi kết nối. Mặc định dùng `.\SQLEXPRESS` với Windows Authentication:
   ```
   Server=.\SQLEXPRESS;Database=SaleConnectDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
   ```
2. Mở `SaleConnect.sln`, đặt **SaleConnect.Web** làm Startup Project, bấm **F5**.
3. Lần chạy đầu, ứng dụng tự tạo CSDL `SaleConnectDb` và dữ liệu mẫu.

Tài khoản demo (mật khẩu `Pass@123`):
| Email | Vai trò |
|---|---|
| admin@saleconnect.vn | Quản trị viên |
| quanly@saleconnect.vn | Trưởng phòng kinh doanh |
| an.nguyen@saleconnect.vn | Nhân viên kinh doanh |
| binh.tran@saleconnect.vn | Nhân viên kinh doanh |

### Email nhắc lịch
Mặc định `Email:Mode = "Pickup"`: email không gửi đi mà được lưu thành file `.eml` trong `src/SaleConnect.Web/App_Data/emails`, mở bằng Outlook hoặc Thunderbird để xem.

Thử nhanh: đăng nhập, mở một khách hàng, ghi một hoạt động có **hẹn lúc 30 phút nữa**, chờ khoảng 1 phút rồi xem thư mục trên.

Muốn gửi thật (ví dụ Gmail): đặt `Mode = "Smtp"`, điền `Host`, `Port`, `UserName` và **mật khẩu ứng dụng** vào `Password` (không đưa mật khẩu lên GitHub; dùng User Secrets).

| Khoá cấu hình | Ý nghĩa |
|---|---|
| `Reminders:Enabled` | Bật / tắt nhắc lịch |
| `Reminders:IntervalMinutes` | Bao lâu quét một lần |
| `Reminders:LeadTimeMinutes` | Nhắc trước giờ hẹn bao nhiêu phút |
| `Reminders:AppBaseUrl` | Địa chỉ web để chèn đường dẫn vào email |

### Chạy Web API
1. Chạy **SaleConnect.Web** ít nhất một lần để tạo CSDL (API không tự tạo CSDL).
2. Chuột phải Solution → **Configure Startup Projects…** → **Multiple startup projects** → đặt **SaleConnect.Web** và **SaleConnect.PublicApi** là *Start* → F5.
3. Swagger mở ở `https://localhost:7180/swagger`. Gọi `POST /api/auth/login` với `quanly@saleconnect.vn` / `Pass@123`, copy `accessToken`, bấm **Authorize** và dán vào.
4. Hoặc mở file `src/SaleConnect.PublicApi/SaleConnect.PublicApi.http` và bấm **Send request** trên từng yêu cầu.

| Phương thức | Đường dẫn | Mô tả |
|---|---|---|
| POST | /api/auth/login | Đăng nhập, nhận JWT |
| GET | /api/auth/me | Người đang đăng nhập |
| GET, POST | /api/leads | Danh sách (lọc, phân trang) / tạo lead |
| GET, PUT, DELETE | /api/leads/{id} | Xem / sửa / xoá (Trưởng phòng) |
| PATCH | /api/leads/{id}/status | Đổi trạng thái |
| POST | /api/leads/{id}/convert | Chuyển thành khách hàng |
| GET | /api/customers, /api/customers/{id} | Danh sách / chi tiết khách hàng |
| GET | /api/deals/board | Dữ liệu bảng Kanban |
| POST | /api/deals | Tạo cơ hội |
| POST | /api/deals/{id}/stage, /reopen | Chuyển giai đoạn / mở lại |
| GET | /api/quotes, /api/quotes/{id} | Danh sách / chi tiết báo giá |
| POST | /api/quotes/{id}/send, /accept, /reject | Gửi khách / khách đồng ý / từ chối |

Khoá ký JWT (`Jwt:Key` trong `appsettings.json`) chỉ dùng khi phát triển. Khi triển khai thật cần đặt trong biến môi trường hoặc User Secrets.

### Khi cập nhật phiên bản có bảng mới
Ở giai đoạn đầu CSDL được tạo bằng `EnsureCreated`, lệnh này **không thêm bảng mới** vào CSDL đã có.
Khi kéo bản mới (ví dụ thêm Sản phẩm, Báo giá), mở SSMS → chuột phải `SaleConnectDb` → **Delete** (tick *Close existing connections*) rồi chạy lại.
Ứng dụng sẽ tạo lại CSDL kèm dữ liệu mẫu. Khi đã chuyển sang migration thì không cần làm vậy nữa.

### Chuyển sang dùng Migration
Lúc đầu CSDL được tạo bằng `EnsureCreated`. Để quản lý thay đổi CSDL bằng migration:
```
dotnet tool install --global dotnet-ef --version 8.*
# Xoá CSDL SaleConnectDb cũ trong SSMS (nếu có), rồi chạy ở thư mục gốc solution:
dotnet ef migrations add InitialCreate -p src/SaleConnect.Infrastructure -s src/SaleConnect.Web -o Data/Migrations
```
`DataSeeder` tự nhận ra đã có migration và chuyển sang `Migrate()`.

### Chạy kiểm thử
```
dotnet test
```

## Điểm kỹ thuật đáng chú ý
- **Rich domain model:** quy tắc nằm trong entity, ví dụ cơ hội đã đóng không thể chuyển giai đoạn, lead đã chuyển đổi không thể sửa, thất bại bắt buộc có lý do. Vi phạm sẽ ném `DomainException`, `DomainExceptionFilter` bắt và hiện thông báo.
- **Aggregate root:** `Contact` và `Deal` được tạo qua `Customer.AddContact()` và `Customer.AddDeal()`. Collection để dạng chỉ đọc, EF Core ghi qua field private.
- **Specification pattern:** mỗi truy vấn là một lớp có tên, Repository dùng chung cho mọi entity.
- **Chuyển đổi Lead nguyên tử:** khách hàng, người liên hệ, cơ hội và cập nhật lead được lưu trong **một lần `SaveChanges`**, tức một transaction.
- **Bảo mật:** chống CSRF cho mọi POST (kể cả AJAX kéo thả), chống Open Redirect ở trang đăng nhập, khoá tài khoản sau 5 lần sai, tài khoản bị khoá bị đăng xuất trong vòng 1 phút.
- **Báo giá sao chép giá:** dòng báo giá lưu tên, đơn vị, đơn giá tại thời điểm lập; đổi giá sản phẩm không làm thay đổi báo giá đã gửi.
- **Khách đồng ý báo giá:** báo giá và cơ hội được cập nhật trong một lần `SaveChanges`.
- **Dấu thập phân:** giao diện tiếng Việt nhưng model binding dùng dấu "." vì ô nhập số của trình duyệt luôn gửi "2.5".
- **BackgroundService:** dịch vụ nhắc lịch là Singleton nên tạo scope riêng cho mỗi lần quét để dùng DbContext (Scoped); lỗi một lần quét được ghi log, không làm dừng tiến trình. Chỉ bật ở Web để không gửi trùng khi chạy cùng API.
- **JWT:** token ký HMAC-SHA256, kiểm tra issuer, audience, hạn dùng; quyền theo vai trò dùng chung `[Authorize(Roles = ...)]` với bản web.
- **Lỗi API chuẩn RFC 7807:** `DomainException` được `IExceptionHandler` chuyển thành HTTP 400 `ProblemDetails`; lỗi validate tự trả `ValidationProblemDetails`.
- **SQL Server cascade:** quan hệ `Activity → Deal` để `NoAction` vì SQL Server không cho phép nhiều đường xoá dây chuyền.
