# Chuyển Backend sang SQL Server

Backend hiện dùng EF Core SQL Server với database mặc định `SmartSupermarketSqlServer` trên SQL Server LocalDB. Bộ migrations nằm trong `Backend/Migrations`. Các migrations PostgreSQL cũ được giữ để tham khảo và không được biên dịch vào Backend.

## Chạy

Cài .NET SDK 10 và SQL Server LocalDB trên Windows. Tại thư mục solution, chạy lệnh sau.

```powershell
dotnet run --project Backend
```

Khi khởi động, Backend áp dụng migrations và chạy trình tạo dữ liệu mẫu. Có thể đặt `ConnectionStrings__SqlServerConnection` để dùng một máy SQL Server khác. Mẫu cấu hình nằm trong `Backend/appsettings.example.json`.

Mở WinForms bằng `dotnet run --project Desktop` hoặc WPF bằng `dotnet run --project Desktop.Wpf` ở terminal khác. Các màn hình gọi Backend sẽ sử dụng SQL Server qua Backend.

## Cấu trúc và dữ liệu

- `Backend/Migrations` quản lý cấu trúc SQL Server qua EF Core.
- `Backend/Data/products_seed.json` chứa danh mục sản phẩm mẫu.
- `Backend/Data/demo_inventory.json` chứa các tình huống tồn kho mẫu cho môi trường Development.
- `docs/archive/sql` lưu các script SQL cũ và bản SQL Server tham khảo. Backend không cần chạy các script này khi khởi động.

Dữ liệu đang có trong PostgreSQL chưa được sao chép tự động. PostgreSQL và các tệp cũ được giữ nguyên. Nếu cần giữ dữ liệu demo đã nhập trước đây, cần thực hiện bước chuyển dữ liệu riêng và đối chiếu số lượng bản ghi.

Mục Danh mục SQL Server được bổ sung trước đây vẫn dùng database riêng `SmartSupermarketCourse`. Dữ liệu mục này chưa đồng bộ với Backend. Các màn hình nghiệp vụ chính gọi Backend sử dụng `SmartSupermarketSqlServer`.

## Kiểm tra

```powershell
dotnet build SmartSupermarket.slnx -c Release
dotnet ef migrations list --project Backend --context AppDbContext
```

Đã kiểm tra tạo database LocalDB mới, áp dụng migration và khởi động Backend trên máy phát triển. Cần kiểm tra trực tiếp các luồng WinForms/WPF, đặc biệt nhập kho, bán hàng và báo cáo trước khi nộp.
