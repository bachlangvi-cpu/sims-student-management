# SIMS – Quản lý thông tin sinh viên

Dự án nhóm BTEC SE08201 sử dụng ASP.NET Core MVC (.NET 8), Entity Framework Core và SQL Server. Cổng đào tạo hỗ trợ ba vai trò Admin, Teacher và Student, với các chức năng quản lý sinh viên, môn học, lớp, thời khóa biểu, điểm, điểm danh, yêu cầu học lại và xuất CSV.

## Dựng SQL Server trên máy thành viên

1. Trong SQL Server Management Studio, kết nối tới SQL Server của máy rồi chạy [`database/01-setup-sims.sql`](database/01-setup-sims.sql). Script tạo database `Sims08201` và các bảng SIMS. Có thể chạy lại script khi cần kiểm tra cấu trúc.
2. Mở [`database/02-create-demo-admin.sql`](database/02-create-demo-admin.sql), thay `NULL` ở biến `@DemoPassword` bằng mật khẩu demo do bạn chọn, rồi chạy script trên database vừa dựng. Tên đăng nhập là `sims_demo_admin`.
3. `SIM/appsettings.json` dùng `localhost\SQLEXPRESS` và xác thực Windows. Nếu máy dùng instance khác, đặt chuỗi kết nối riêng. Ví dụ chạy trong PowerShell và thay `YOUR_INSTANCE` bằng tên instance trên máy:

   ```powershell
   $env:ConnectionStrings__DefaultSqlServer = 'Server=YOUR_INSTANCE;Database=Sims08201;Integrated Security=True;TrustServerCertificate=True;'
   dotnet run --project .\SIM --launch-profile https
   ```

## Chạy web và kiểm thử

- Mở `SIM.sln` bằng Visual Studio 2022 có workload **ASP.NET and web development** và .NET 8 SDK. Chọn project `SIM` và chạy profile `https`.
- Đăng nhập bằng Admin demo để tạo tài khoản Teacher và Student, rồi tạo môn học và lớp demo.
- Chạy bộ xUnit bằng **Test Explorer → Run All Tests** hoặc lệnh `dotnet test .\SIM.sln` ở thư mục gốc.
