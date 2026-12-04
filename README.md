# SIMS – Quản lý thông tin sinh viên

Dự án nhóm BTEC SE08201 sử dụng ASP.NET Core MVC (.NET 8), Entity Framework Core và SQL Server. Bản hiện tại gồm giao diện CoreUI, luồng kiểm tra tài khoản và các trang khung cho sinh viên và học phần.

## Chạy trên máy cá nhân

1. Mở `SIM.sln` bằng Visual Studio 2022 với workload ASP.NET và SDK .NET 8.
2. Chuẩn bị cơ sở dữ liệu SQL Server `Sims08201` với bảng `Users` tương ứng với `SIM/SimsDB/Entities/User.cs`. Bản hiện tại chưa có script SQL hoặc dữ liệu mẫu.
3. Cấu hình chuỗi kết nối của máy bằng biến môi trường `ConnectionStrings__DefaultSqlServer`. `SIM/appsettings.json` dùng cấu hình mẫu cho SQL Server Express cục bộ với xác thực Windows.
4. Chạy project `SIM` trong Visual Studio.
