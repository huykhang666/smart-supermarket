# Sửa giao diện Admin WPF

Rà và chỉnh bản Admin WPF hiện tại của Smart Supermarket. Giữ bố cục và phong cách của WPF nhân viên mà chủ dự án đã làm. Phạm vi lần này là giao diện trong `Desktop.Wpf`, gồm XAML, style và code xử lý bố cục nếu cần. Giữ nguyên API, backend, database, phân quyền và luồng nghiệp vụ. `ANTIGRAVITY-WPF-ADMIN.md` là tài liệu chức năng tham chiếu.

## Ưu tiên sửa

1. **Sidebar Admin** — Trong `Desktop.Wpf/Views/Windows/AdminMainWindow.xaml`, template lấy `Tag` làm nội dung icon, trong khi `Nav_Click` dùng `Tag` để điều hướng. Tách icon khỏi khóa điều hướng và dùng mẫu icon trong `EmployeeMainWindow.xaml`. Kiểm tra đủ 15 mục, icon khi thu gọn, tooltip, trạng thái đang chọn, cuộn menu và nút đăng xuất. Kiểm tra tên tài khoản dài trên thanh tiêu đề để không che các nút cửa sổ.
2. **Thanh lọc Báo cáo** — Trong `ReportsPage.xaml`, hai ô ngày đang rộng 130 và chưa chỉ định định dạng ngắn. Dùng mẫu DatePicker trong `AiCopilotPage.xaml` để hiển thị đủ `dd/MM/yyyy` và icon lịch. Bố trí tab và cụm lọc để có thể xuống hàng khi thiếu chỗ. Kiểm tra cả lúc sidebar mở và lúc thu gọn.
3. **Bảng Báo cáo và Khuyến mãi** — Rà `ReportsPage.xaml` và `PromotionsPage.xaml` trước, sau đó kiểm tra Danh mục, Nhà cung cấp, Sản phẩm, Nhập hàng, Kho, Kiểm kê, Khách hàng, Nhân viên và các hộp thoại Admin. Căn từng cặp header/cell theo quy tắc bên dưới. Kiểm tra cột trạng thái, điều kiện, tên sản phẩm, tên thu ngân và tên chương trình với dữ liệu dài.

## Quy tắc giao diện

- Lấy bảng **Giao dịch gần nhất** ở `Desktop.Wpf/Views/Pages/DashboardPage.xaml` làm mẫu. Mã, ngày giờ, số lượng, số tiền, phương thức ngắn và badge trạng thái **căn giữa cả tiêu đề lẫn dữ liệu**. Tên, email, mô tả và điều kiện dài căn trái. Áp dụng theo từng cột, tránh đổi style hàng loạt làm lệch các bảng đang đúng.
- Chia chiều rộng theo nội dung. Dùng độ rộng tối thiểu đủ tiêu đề, ưu tiên cột tên được co giãn. Tên dài dùng dấu ba chấm kèm tooltip để xem đầy đủ. Giữ màu chữ, chiều cao dòng, padding và bo góc theo các mẫu WPF đã có.
- Dùng lại tài nguyên trong `Desktop.Wpf/Resources/Colors.xaml` và `Components.xaml`. Kiểm tra các trạng thái hover, chọn, vô hiệu hóa và popup. Dropdown chưa chọn cần có chữ hướng dẫn. Khi tải, trống hoặc lỗi, hiển thị trạng thái rõ thay cho khung trắng. Thông báo trống căn giữa vùng kết quả. Lỗi dài đặt riêng để giữ vị trí nút và bộ lọc.
- Giữ các trang dùng chung hoạt động và trình bày đúng ở cả Admin lẫn Staff. Sửa tại trang hoặc style cụ thể nếu thay đổi style chung làm lệch màn khác.

## Kiểm tra trước khi bàn giao

- Build `Desktop.Wpf/Desktop.Wpf.csproj` rồi chạy bản vừa build. Kiểm tra trực quan ở cửa sổ lớn và gần kích thước tối thiểu, sidebar mở và thu gọn.
- Thử bảng trống và bảng có dữ liệu. Kiểm tra tên dài, số tiền lớn, ngày đủ năm, badge trạng thái, dropdown và nút ở cuối hàng. Nếu thiếu dữ liệu thật, dùng dữ liệu preview cục bộ để kiểm tra bố cục.
- Gửi ảnh sau khi sửa của sidebar mở/thu gọn, thanh lọc Báo cáo và ít nhất một bảng có dữ liệu. Ghi rõ các màn đã mở kiểm tra và các mục còn vướng.
