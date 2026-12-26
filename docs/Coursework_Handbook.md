# Hướng dẫn đồ án Smart Supermarket

## Phạm vi

WinForms và WPF có thể mở mô-đun **Danh mục SQL Server** dùng chung thư viện `Coursework.Data`. Mô-đun này có dữ liệu riêng trong `SmartSupermarketCourse`. Các màn hình POS, nhập kho, kiểm kho và báo cáo gọi Backend sử dụng SQL Server `SmartSupermarketSqlServer`. Hai database SQL Server chưa đồng bộ với nhau.

## Chạy từ mã nguồn

Cài .NET SDK 10 và SQL Server LocalDB trên Windows. Mở terminal tại thư mục chứa `SmartSupermarket.slnx`.

```powershell
dotnet run --project Desktop
```

Hoặc chạy WPF bằng lệnh sau.

```powershell
dotnet run --project Desktop.Wpf
```

Trong WinForms chọn **Danh mục SQL Server** ở thanh bên. Trong WPF mở trang sản phẩm rồi chọn nút **Danh mục SQL Server**. Khi mở lần đầu, ứng dụng áp dụng migrations và tạo dữ liệu mẫu nếu chưa có danh mục. Ngày hết hạn mẫu được đặt cố định vào cuối tháng 12/2026.

Nếu dùng màn hình gọi Backend, cần chạy Backend ở terminal riêng bằng `dotnet run --project Backend`. Xem thêm [hướng dẫn chuyển SQL Server](SQLServer_Migration.md).

Mặc định mô-đun dùng SQL Server LocalDB, database `SmartSupermarketCourse`. Có thể đặt biến môi trường `SMART_SUPERMARKET_COURSE_DB` thành chuỗi kết nối SQL Server của máy đang dùng trước khi khởi động ứng dụng.

## Kiểm tra

```powershell
dotnet run --project Coursework.SmokeTests
dotnet build SmartSupermarket.slnx -c Release
```

Bài kiểm tra dịch vụ tạo bản ghi riêng, kiểm tra thao tác sản phẩm, bán hàng, tồn kho, doanh thu và nhập dữ liệu rồi dọn các bản ghi kiểm thử. Cần kiểm tra thêm thao tác trực tiếp trên cả hai giao diện, xuất Excel/PDF, xem trước khi in và nhập CSV mẫu trong `Coursework.Data/Samples`.

## Cấu trúc và xuất bản

`CatalogService` xử lý nghiệp vụ và `CatalogDbContext` ánh xạ dữ liệu. Sơ đồ bảng nằm trong `output/Coursework_ERD.png`. Migrations nằm trong `Coursework.Data/Migrations`; tập lệnh tạo cấu trúc nằm trong `Coursework.Data/Database/CourseCatalog.SqlServer.sql`.

Bản Windows x64 đã xuất trước khi chuyển Backend nằm trong `output/publish/WinForms` và `output/publish/WPF`. Cần xuất bản lại sau thay đổi. Bản xuất kèm .NET vẫn cần SQL Server và Backend cho các màn hình tương ứng.

## Nghiệm thu

- Mở cùng danh mục trên hai giao diện và kiểm tra dữ liệu hiển thị sau khi tải lại.
- Thử thêm, sửa, tìm kiếm và nhập CSV, kiểm tra thông báo khi dữ liệu không hợp lệ.
- Bán hàng, kiểm tra tồn kho và đối chiếu báo cáo theo ngày.
- Kiểm tra biểu đồ, xuất tệp và xem trước khi in.
- Chạy bản xuất trên máy khác, ghi kết quả và quay video demo.
- Điền tên thành viên và phân công thực tế vào hồ sơ nộp.
