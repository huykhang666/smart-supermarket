# Bàn giao triển khai giao diện nhân viên WPF

Hoàn thiện phần nhân viên của Smart Supermarket trong `Desktop.Wpf`. Giữ thiết kế WPF hiện tại của chủ dự án và bổ sung các thao tác nhân viên đang có trong ứng dụng WinForms ở `Desktop`. Bản bàn giao này là yêu cầu triển khai, các mục bên dưới cần được kiểm tra lại với mã nguồn hiện tại trước khi sửa.

## Phạm vi

- Thay đổi trong `Desktop.Wpf`, gồm XAML, code xử lý giao diện, trạng thái phiên, điều hướng và kết nối phía client.
- Tái sử dụng API, backend, luồng phân quyền và dịch vụ hiện có của dự án. Giữ nguyên mã nguồn `Backend`, dự án WinForms, endpoint, schema và hợp đồng dữ liệu.
- Đối chiếu code WinForms để xác định thao tác, quyền và trường dữ liệu. Khi chưa tìm được API hoặc dịch vụ tương ứng, ghi rõ màn, thao tác và phần cần xác nhận trong báo cáo bàn giao. Trạng thái thành công phải đến từ kết quả thực.

## Mẫu thiết kế cần bám theo

- `Desktop.Wpf/Views/Windows/EmployeeMainWindow.xaml` là mẫu khung chính. Giữ thanh tiêu đề, sidebar có thu gọn, vùng nội dung, logo và quy cách icon hiện tại.
- `PosPage.xaml` là mẫu bố cục bán hàng. Giữ vùng tra cứu hàng bên trái, giỏ và thanh toán bên phải.
- `OrdersPage.xaml` và `ProductsPage.xaml` là mẫu thanh thao tác, tìm kiếm, bộ lọc, bảng và trạng thái cho Kho, Nhập hàng và Kiểm kê.
- `DashboardPage.xaml` là mẫu card KPI. `SettingsPage.xaml` là mẫu chia nhóm cho biểu mẫu dài.
- Lấy `CashPaymentDialog.xaml`, `QrPaymentWindow.xaml` và `ReceiptPreviewWindow.xaml` làm mẫu hộp thoại. Hộp duyệt quản lý lấy cách hiển thị ô PIN và bàn phím số từ `LoginWindow.xaml`.
- Dùng lại `Desktop.Wpf/Resources/Colors.xaml` và `Components.xaml`, gồm các style `TechPrimaryBtn`, `TechSecondaryBtn`, `TechSuccessBtn`, `TechDangerBtn`, `TechCard`, `TechDataGrid*` và icon WPF UI. Bám theo nền sáng, card trắng, xanh chủ đạo, kiểu chữ và khoảng cách đang dùng. Kiểm tra độ tương phản khi bật chế độ tối.

## Màn đã có cần hoàn thiện

- [ ] **Khung nhân viên** — Gắn mục Dashboard, Ca làm việc, Kho & HSD, Nhập hàng, Kiểm kê và Trợ lý AI. Thêm tên nhân viên, đồng hồ, trạng thái ca, số đơn nhập, chỉ báo tồn thấp và chuông thông báo theo dữ liệu hiện có. Tách Đăng xuất và Chốt ca. Giữ trạng thái giỏ và đơn tạm khi nhân viên đổi trang trong cùng phiên.
- [ ] **POS** — Thêm luồng quét mã vạch và nhấn Enter để đưa đúng sản phẩm vào giỏ rồi trả focus về ô quét. Giữ tìm theo tên và barcode. Gắn F6 giữ/mở đơn tạm, F7 đổi/trả, F9 thanh toán và Ctrl+P in theo WinForms. Yêu cầu PIN quản lý khi nhân viên xóa dòng hoặc hủy giỏ theo quyền hiện có. Nối ô voucher với luồng khuyến mãi hiện có, bổ sung chọn chương trình và áp dụng gợi ý.
- [ ] **Thanh toán** — Hoàn thiện tiền khách đưa, mệnh giá nhanh và tiền thối. Nối VietQR với luồng thanh toán hiện có, thay cấu hình tài khoản demo. Thêm Thẻ POS theo WinForms. Dùng thông tin nhân viên đăng nhập, thông tin đơn từ phản hồi thực và giá trị tính tiền theo quy tắc hiện có. Chỉ xóa giỏ và mở hóa đơn sau khi tạo đơn thành công. Hiển thị lỗi và giữ giỏ nếu giao dịch thất bại. Chặn bấm xác nhận lặp khi đang xử lý.
- [ ] **Xem trước hóa đơn K80** — Giữ mẫu đang có, hiển thị đúng dữ liệu của đơn và nối nút in với dịch vụ in hiện có. Cho phép thử lại khi gửi lệnh in lỗi. Dùng lại mẫu khi in lại từ lịch sử.
- [ ] **Lịch sử đơn hàng** — Hoàn thiện bộ lọc, chi tiết, in lại, xuất dữ liệu và hủy đơn theo quyền và thao tác sẵn có. Hiện tại nút hủy chỉ sửa trạng thái ở bảng. Cập nhật dữ liệu từ kết quả thực và đặt nhãn xuất đúng định dạng tệp.
- [ ] **Sản phẩm / Kho & HSD** — Giữ tra cứu sản phẩm, bổ sung lọc đủ hàng, sắp hết, hết hàng, danh sách lô cận/hết hạn, số liệu tồn và xuất báo cáo theo dữ liệu thực. Nút Tạo phiếu nhập mở màn Nhập hàng. Kiểm kê nhanh dùng chung luồng kiểm kê. Chuyển kho nội bộ bên WinForms mới có phần mô tả, chỉ bổ sung thao tác nếu xác minh được luồng hiện có.
- [ ] **Dashboard nhân viên** — Gắn vào sidebar. Hiển thị số đơn, doanh thu, số khách phục vụ, số món bán, top sản phẩm, checklist và cảnh báo quầy theo dữ liệu sẵn có. Ghi rõ phạm vi ca hoặc ngày trên các chỉ số. Trang Dashboard hiện được mở từ khung admin, nên khi bổ sung nội dung nhân viên phải giữ đúng cách hiển thị cho từng vai trò.
- [ ] **Cài đặt quầy** — Đọc, lưu và khôi phục cấu hình máy in, khổ giấy, âm thanh và giao diện theo luồng hiện có. Nối nút in thử và kiểm tra kết nối để báo kết quả thật. Kiểm tra lại chế độ sáng/tối trên các màn.

## Màn và hộp thoại bổ sung

- [ ] **Đơn tạm** — Bảng liệt kê thời điểm giữ, số món và tổng tiền. Cho chọn đơn để nạp hoặc xóa từng đơn, xác nhận xử lý giỏ đang mở trước khi nạp. Khôi phục thông tin khách, voucher và thanh toán đã lưu cùng đơn.
- [ ] **Duyệt PIN quản lý** — Hiện món hoặc giỏ cần duyệt, lý do và ô nhập PIN. Hiển thị trạng thái chờ, duyệt, từ chối hoặc sai PIN. Tái sử dụng cho xóa dòng và hủy giỏ.
- [ ] **Đổi/trả hàng** — Tìm hóa đơn, xem dòng hàng và số lượng còn được trả, chọn món/số lượng, nhập lý do, xem tiền hoàn, xác nhận và xem/in chứng từ.
- [ ] **Chọn khuyến mãi** — Danh sách chương trình đang hiệu lực, điều kiện, mức giảm, nút chọn và phản hồi khi giỏ chưa đủ điều kiện.
- [ ] **Ca làm việc và chốt ca** — Mở ca với tiền đầu ca, hiển thị giờ mở, doanh thu theo phương thức, danh sách đơn và tiền két dự kiến. Hộp chốt ca có tiền kiểm đếm, chênh lệch, lý do hoặc giải trình, xác nhận và xem/in báo cáo Z. Đối chiếu thêm trường liên quan đến bù chênh lệch trong WinForms.
- [ ] **Nhập hàng** — Quét hoặc nhập mã, xem và sửa số lượng trong danh sách, xử lý mã chưa có theo luồng hiện có, xác nhận nhập kho và hiển thị kết quả.
- [ ] **Kiểm kê** — Tạo/mở phiên, quét mã, cập nhật thực đếm, so sánh tồn hệ thống, ghi lý do chênh lệch, xóa dòng, xem lịch sử, hoàn tất, đối soát và xuất Excel/PDF.
- [ ] **Trợ lý AI bán lẻ** — Ba nhóm dự báo nhập hàng, báo cáo doanh thu và phân tích sản phẩm. Dùng bộ lọc và kết quả tương ứng với API hiện có, có trạng thái đang chạy, trống và lỗi.
- [ ] **Popup thông báo** — Mở từ chuông. Hiển thị danh sách, đã đọc/chưa đọc, trạng thái trống và thao tác đánh dấu đã đọc phù hợp với nguồn dữ liệu. Popup WinForms hiện chủ yếu có trạng thái trống, nên xác minh nguồn trước khi nối.

## Mã nguồn WinForms để đối chiếu

| Luồng | File trong repo |
| --- | --- |
| Khung nhân viên và popup thông báo | `Desktop/EmployeeMainForm.cs`, `Desktop/Views/StaffNotificationsView.cs` |
| POS, đơn tạm, quản lý duyệt, đổi/trả | `Desktop/Views/PosScanView.cs`, `Desktop/Forms/FormParkedOrders.cs`, `Desktop/Forms/ManagerApprovalDialog.cs`, `Desktop/Forms/FormPosReturn.cs` |
| Thanh toán và in | `Desktop/Services/PaymentService.cs`, `Desktop/Forms/FormThanhToanVietQR.cs`, `Desktop/Services/ThermalBillPrinterService.cs` |
| Ca làm và báo cáo Z | `Desktop/Views/StaffShiftView.cs`, `Desktop/Forms/ShiftCloseSummaryDialog.cs`, `Desktop/Services/ShiftReportPdfService.cs` |
| Kho, nhập hàng và kiểm kê | `Desktop/Views/InventoryView.cs`, `Desktop/Views/ImportGoodsView.cs`, `Desktop/Views/StockAuditView.cs`, `Desktop/Views/CreateStockAuditForm.cs`, `Desktop/Views/SelectLossReasonForm.cs`, `Desktop/Views/AuditHistoryDialog.cs` |
| Dashboard và AI | `Desktop/Views/StaffDashboardView.cs`, `Desktop/Views/AiCopilotView.cs` |

Trong WPF, kiểm tra `Desktop.Wpf/Services/ApiService.cs` và `AuthService.cs` trước khi bổ sung kết nối phía client. Kiểm tra quyền, trường dữ liệu và kết quả lỗi theo từng luồng.

## Thứ tự triển khai và nghiệm thu

1. **Khung nhân viên và POS.** Mở được các mục đã triển khai, đổi trang không mất giỏ, quét Enter thêm đúng hàng, PIN từ chối giữ nguyên giỏ, chọn được đơn tạm, thanh toán lỗi giữ nguyên dữ liệu, hóa đơn dùng mã đơn thật.
2. **Ca làm và lịch sử đơn.** Thử mở ca → bán hàng → xem đơn → đối soát tiền → chốt ca → xem/in báo cáo Z. Kiểm tra in lại và quyền hủy đơn.
3. **Kho, Nhập hàng và Kiểm kê.** Thử bộ lọc tồn/HSD, quét nhập hàng, tạo phiên kiểm kê, ghi chênh lệch, hoàn tất, đối soát và xuất tệp.
4. **Dashboard, thông báo, AI và cài đặt.** Kiểm tra dữ liệu theo đúng phạm vi, lưu và mở lại cấu hình, chạy các màn ở kích thước nhỏ, thử sidebar thu gọn, bàn phím và chế độ sáng/tối.

Build `Desktop.Wpf/Desktop.Wpf.csproj` và chạy bằng tài khoản nhân viên để kiểm tra điều hướng và các luồng đã làm. Với giao dịch ghi dữ liệu, kiểm tra cả thành công và thất bại trên môi trường thử nghiệm. Ghi rõ thao tác nào đã xác minh và thao tác nào cần máy quét, máy in K80 hoặc thiết bị thanh toán để kiểm tra tiếp. Bàn giao danh sách màn đã xong, các mục còn thiếu và nguyên nhân cụ thể.
