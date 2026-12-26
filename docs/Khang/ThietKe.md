# PHẦN THIẾT KẾ HỆ THỐNG VÀ CƠ SỞ DỮ LIỆU (MỤC 3.3 – 3.5)

**Người thực hiện:** Khang  
**Phạm vi:** Đặc tả 4 Use Case cốt lõi (Mục 3.3), Kiến trúc & Luồng giao tiếp Desktop–Backend (Mục 3.4), Đối chiếu & Thiết kế CSDL (Mục 3.5) và 9 sơ đồ hệ thống (KH01–KH09).

---

## 3.3. Đặc tả Use Case cốt lõi

Hệ thống Smart SuperMarket phân quyền theo mô hình Role-Based Access Control (RBAC) thông qua JWT Bearer Token. Dưới đây là đặc tả chi tiết 4 Use Case trọng tâm gắn với mã yêu cầu chức năng (YC) dùng chung toàn nhóm:

### 3.3.1. Use Case UC01 — Đăng nhập hệ thống (Mã YC: YC01)
| Thành phần | Nội dung đặc tả |
| :--- | :--- |
| **Mã YC tương ứng** | **YC01** (Xác thực và phân quyền người dùng) |
| **Tác nhân (Actor)** | Admin, Manager, Staff |
| **Điều kiện trước (Pre-condition)** | Tài khoản đã tồn tại trong bảng `Users` với trạng thái `UserStatus.Active` (Status = 1); ứng dụng Desktop đã kết nối tới Backend API. |
| **Luồng chính (Main Flow)** | 1. Người dùng mở ứng dụng Desktop WinForms, màn hình `LoginForm` hiển thị.<br>2. Người dùng nhập tên đăng nhập/email (`identifier`), mật khẩu (`password`) và nhấn nút **Đăng nhập** (`btnLogin`).<br>3. `LoginForm` kiểm tra rỗng tại client, sau đó gửi yêu cầu `POST /api/Auth/login` dạng JSON.<br>4. `AuthController.Login` gọi `AuthService.LoginAsync(request)` để xác minh `PasswordHash` (BCrypt), cập nhật trạng thái phiên đăng nhập và sinh `AccessToken` (JWT) kèm `RefreshToken`.<br>5. Client lưu thông tin phiên vào `CurrentSession`, phân luồng mở `MainForm` (Admin/Manager) hoặc `EmployeeMainForm` (Staff). |
| **Ngoại lệ (Exceptions)** | - **E1 (Thiếu thông tin):** Tên đăng nhập hoặc mật khẩu rỗng $\rightarrow$ `LoginForm` cảnh báo tại chỗ, không gọi API.<br>- **E2 (Sai thông tin / Bị khóa):** Backend trả về HTTP `401 Unauthorized` hoặc `400 BadRequest` kèm `ApiResult.Failure` $\rightarrow$ hiển thị thông báo lỗi.<br>- **E3 (Mất kết nối API):** Timeout sau 5 giây $\rightarrow$ thông báo không thể kết nối máy chủ. |
| **Kết quả (Post-condition)** | Người dùng được cấp JWT Token hợp lệ và chuyển vào giao diện chức năng đúng với vai trò (`Role`). |

### 3.3.2. Use Case UC02 — Nhập hàng vào kho (Mã YC: YC03)
| Thành phần | Nội dung đặc tả |
| :--- | :--- |
| **Mã YC tương ứng** | **YC03** (Quản lý phiếu nhập kho và lô hàng theo hạn sử dụng) |
| **Tác nhân (Actor)** | Admin, Manager |
| **Điều kiện trước (Pre-condition)** | Người dùng đã đăng nhập với vai trò `Admin` hoặc `Manager` (JWT có claim `Role = Admin,Manager`); Nhà cung cấp và Sản phẩm đã tồn tại trong hệ thống. |
| **Luồng chính (Main Flow)** | 1. Người dùng mở chức năng Nhập hàng (`ImportGoodsView` / `CreateImportReceiptForm`), chọn Nhà cung cấp và nhập ghi chú.<br>2. Client gửi `POST /api/import-receipts`; `ImportReceiptController.CreateReceipt` gọi `ImportReceiptService.CreateImportReceiptAsync` tạo phiếu nháp với `Status = ImportStatus.Draft` và mã `IMP-yyyyMMdd-xxxx`.<br>3. Người dùng chọn sản phẩm, nhập số lượng (`Quantity`), giá vốn (`CostPrice`), hạn sử dụng (`ExpiryDate`) và gửi `POST /api/import-receipts/{id}/details`.<br>4. `ImportReceiptService.AddImportDetailAsync` kiểm tra trạng thái phiếu phải là `Draft`, tính `SubTotal = Quantity * CostPrice` và cập nhật `TotalAmount`.<br>5. Người dùng nhấn Xác nhận nhập kho; client gọi `POST /api/import-receipts/{id}/confirm`.<br>6. `ImportReceiptService.ConfirmImportReceiptAsync` cộng tồn kho `Inventory`, tạo lô `InventoryBatch`, ghi `StockHistory` và đổi trạng thái phiếu thành `Confirmed`. |
| **Ngoại lệ (Exceptions)** | - **E1 (Không đủ quyền):** Tài khoản `Staff` gọi API $\rightarrow$ Backend trả về HTTP `403 Forbidden`.<br>- **E2 (Hạn sử dụng không hợp lệ):** `ExpiryDate` nhỏ hơn ngày hiện tại + 7 ngày $\rightarrow$ ném `InvalidOperationException` (HTTP `400`).<br>- **E3 (Hủy phiếu):** Người dùng chọn hủy phiếu nháp qua `DELETE /api/import-receipts/{id}` $\rightarrow$ chuyển trạng thái `Cancelled`, không cộng tồn kho. |
| **Kết quả (Post-condition)** | Phiếu nhập chuyển sang trạng thái `Confirmed`, số lượng tồn kho và lô hàng theo hạn sử dụng được cập nhật chính xác trong CSDL. |

### 3.3.3. Use Case UC03 — Bán hàng tại quầy POS (Mã YC: YC04)
| Thành phần | Nội dung đặc tả |
| :--- | :--- |
| **Mã YC tương ứng** | **YC04** (Tạo đơn hàng, áp dụng khuyến mãi, thanh toán và trừ kho) |
| **Tác nhân (Actor)** | Staff (Thu ngân), Manager |
| **Điều kiện trước (Pre-condition)** | Thu ngân đã đăng nhập và mở ca làm việc; sản phẩm đang ở trạng thái `ProductStatus.Active` và còn tồn kho tại chi nhánh (`QuantityInStock > 0`). |
| **Luồng chính (Main Flow)** | 1. Thu ngân mở màn hình `PosScanView`, quét mã vạch (`Barcode`) hoặc tìm kiếm sản phẩm để đưa vào giỏ hàng POS.<br>2. Hệ thống kiểm tra tồn kho và cho phép áp dụng chương trình khuyến mãi (`GET /api/v1/promotions/active`) hoặc Voucher khách hàng thành viên.<br>3. Thu ngân chọn phương thức thanh toán (Tiền mặt hoặc VietQR qua `FormThanhToanVietQR`) và bấm Thanh toán.<br>4. Client gửi `POST /api/v1/orders` kèm danh sách sản phẩm và thông tin thanh toán.<br>5. `OrderController.Create` gọi `OrderService.CreateOrderAsync` kiểm tra tồn tại sản phẩm, kiểm tra `QuantityInStock >= TotalUnitsRequired`, tính toán giảm giá, lưu `Order`, `OrderDetail`, `Payment`, trừ `Inventory` / `InventoryBatch` (theo FEFO) và ghi `StockHistory`.<br>6. Client gọi `InvoicePdfService` hoặc `ThermalBillPrinterService` để in hóa đơn cho khách. |
| **Ngoại lệ (Exceptions)** | - **E1 (Giỏ hàng rỗng):** Gửi đơn không có sản phẩm $\rightarrow$ HTTP `400 BadRequest`.<br>- **E2 (Thiếu tồn kho):** Tồn kho thực tế nhỏ hơn số lượng mua $\rightarrow$ từ chối tạo đơn, không trừ kho và cảnh báo thu ngân.<br>- **E3 (Lỗi API / Offline):** Hiển thị thông báo lỗi an toàn, giữ nguyên trạng thái giỏ hàng để thu ngân xử lý lại hoặc tạm lưu đơn (`FormParkedOrders`). |
| **Kết quả (Post-condition)** | Đơn hàng được lưu thành công (`OrderStatus.Completed`), tồn kho giảm tương ứng, điểm tích lũy khách hàng được cộng (nếu có) và hóa đơn được in. |

### 3.3.4. Use Case UC04 — Thống kê và xuất báo cáo (Mã YC: YC05)
| Thành phần | Nội dung đặc tả |
| :--- | :--- |
| **Mã YC tương ứng** | **YC05** (Xem biểu đồ thống kê, lọc dữ liệu và xuất Excel/PDF) |
| **Tác nhân (Actor)** | Admin, Manager |
| **Điều kiện trước (Pre-condition)** | Người dùng đăng nhập với quyền `Admin` hoặc `Manager`; hệ thống có dữ liệu phát sinh từ đơn hàng, tồn kho hoặc ca làm việc. |
| **Luồng chính (Main Flow)** | 1. Người dùng mở màn hình `ReportsView`, chọn tab báo cáo (Doanh thu & Lợi nhuận gộp, Top bán chạy, Hàng cận/quá hạn, Báo cáo kết ca).<br>2. Người dùng chọn khoảng thời gian hoặc ngưỡng ngày cận hạn (`daysThreshold`) và bấm Lọc.<br>3. `ReportsView` gửi yêu cầu HTTP GET tới `ReportController` (ví dụ: `/api/v1/reports/best-sellers`, `/api/v1/reports/inventory-expiry`).<br>4. Backend tổng hợp số liệu từ `AppDbContext` và trả về JSON; client hiển thị lên biểu đồ và `DataGridView`.<br>5. Người dùng nhấn nút **Xuất Excel** hoặc **In Biên Bản Kết Ca (Z-Report PDF)**.<br>6. Client gọi `ExcelExportService.ExportDataGridViewToExcel(...)` hoặc `ShiftReportPdfService` để tạo và lưu tệp báo cáo. |
| **Ngoại lệ (Exceptions)** | - **E1 (Không có dữ liệu trong kỳ):** Hiển thị bảng trống và giá trị KPI bằng 0, không phát sinh lỗi.<br>- **E2 (File đang được mở bởi Excel hoặc lỗi ghi đĩa):** Bắt ngoại lệ I/O và thông báo để người dùng đóng tệp trước khi xuất lại. |
| **Kết quả (Post-condition)** | Dữ liệu thống kê được hiển thị trực quan và tệp báo cáo `.xlsx` / `.pdf` được xuất thành công ra máy trạm. |

---

## 3.4. Kiến trúc hệ thống và luồng giao tiếp Desktop – Backend

### 3.4.1. Mô hình các tầng kiến trúc thực tế
Dự án Smart SuperMarket được xây dựng theo kiến trúc **Client–Server phân tầng** trên nền tảng **.NET 10**:

1. **Tầng Giao diện (Presentation Layer – `Desktop/` & `Frontend/`)**:
   - Ứng dụng Desktop sử dụng **C# WinForms (.NET 10 Windows)** kết hợp thư viện giao diện `AntdUI` và `FontAwesome.Sharp`.
   - Quản lý trạng thái phiên toàn cục qua `CurrentSession` (lưu `UserId`, `Role`, `JwtToken`) và bộ đệm cục bộ `DataStore`.
   - Tích hợp các dịch vụ xuất tài liệu trực tiếp tại client: `ExcelExportService`, `InvoicePdfService`, `ShiftReportPdfService`, `StockAuditPdfService`, `ThermalBillPrinterService`.
2. **Tầng Giao tiếp API (HTTP REST + JWT Bearer)**:
   - WinForms giao tiếp bất đồng bộ (`async/await`) với Backend thông qua `HttpClient` tới địa chỉ gốc `AppTheme.ApiBaseUrl`, đính kèm header `Authorization: Bearer <token>`.
   - Dữ liệu trao đổi chuẩn hóa theo định dạng JSON bọc trong lớp `ApiResult<T>` (gồm `IsSuccess`, `Message`, `Data`).
3. **Tầng Trình bày API & Nghiệp vụ Backend (`Backend/Features/*`)**:
   - Tổ chức theo **Vertical Slice / Feature-based** gồm 15 phân hệ (`Auth`, `Products`, `Categories`, `Suppliers`, `Inventory`, `Import`, `Orders`, `Payments`, `Promotions`, `Customers`, `Employees`, `Reports`, `Checkout`, `Admin`, `AI`).
   - Mỗi phân hệ tách rõ 3 lớp: **Controller** (tiếp nhận request, kiểm tra `[Authorize]`) $\rightarrow$ **Service** (xử lý logic nghiệp vụ, kiểm tra ràng buộc) $\rightarrow$ **Repository** (truy vấn dữ liệu qua EF Core).
4. **Tầng Hạ tầng & Dữ liệu (`Backend/Infrastructure/`)**:
   - `AppDbContext` (Entity Framework Core) quản lý **31 `DbSet`** ánh xạ các thực thể trong `Backend/Domain/Entities`.
   - Lưu ý xác minh thực tế từ `DependencyInjection.cs`: Dự án có bộ Migration cho cấu trúc CSDL quan hệ (PostgreSQL/SQL Server), đồng thời cấu hình chạy `UseInMemoryDatabase("SmartSupermarketDb")` kèm `SeedData` để thuận tiện kiểm thử và chạy demo độc lập. Ngoài ra phân hệ AI sử dụng thêm `RedisCacheService` và `ILlmClient` (Gemini 2.5 Flash / Groq Llama 3.3).

### 3.4.2. Theo dấu một thao tác thực tế từ Giao diện đến Cơ sở dữ liệu
Xét thao tác **Thanh toán và Tạo đơn hàng bán lẻ tại quầy POS**:

1. **Tầng WinForms UI (`Desktop/Views/PosScanView.cs`)**: Thu ngân quét sản phẩm và nhấn nút thanh toán. Phương thức xử lý sự kiện thu thập danh sách mặt hàng trong `_cart`, đóng gói đối tượng `CreateOrderRequest` thành chuỗi JSON và gọi bất đồng bộ:
   `await _httpClient.PostAsync($"{_apiBaseUrl}/api/v1/orders", content)`.
2. **Tầng API Controller (`Backend/Features/Orders/Controllers/OrderController.cs`)**: Request đi qua pipeline ASP.NET Core (CORS, Authentication, Authorization) vào phương thức `Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)`. Controller ủy quyền xử lý cho `_orderService.CreateOrderAsync(request, cancellationToken)`.
3. **Tầng Service (`Backend/Features/Orders/Services/OrderService.cs`)**: Phương thức `CreateOrderAsync` thực thi tuần tự:
   - Kiểm tra giỏ hàng không rỗng; truy vấn `_dbContext.Products` kiểm tra tính hợp lệ của từng `ProductId`.
   - Gọi `_inventoryRepository.GetByProductAndBranchAsync(item.ProductId, request.BranchId)` để kiểm tra đủ tồn kho theo tỷ lệ quy đổi đơn vị (`ConversionRate`).
   - Tính `TotalAmount`, áp dụng khuyến mãi/voucher thông qua `_promotionRepository`, tạo đối tượng `Order`, `OrderDetail`, `Payment`, trừ `Inventory`/`InventoryBatch` theo thứ tự hạn dùng sớm nhất (FEFO) và ghi `StockHistory`.
4. **Tầng Repository & EF Core (`OrderRepository.cs` & `AppDbContext.cs`)**: Lưu thực thể mới vào `_dbContext.Orders`, `_dbContext.OrderDetails`, `_dbContext.Payments` và gọi `await _dbContext.SaveChangesAsync(cancellationToken)` để ghi nhận xuống cơ sở dữ liệu.
5. **Phản hồi ngược về UI**: `OrderController.Create` trả về HTTP `201 Created` chứa `ApiResult<OrderDto>`. `PosScanView` đọc `orderId`, cập nhật `DataStore`, gọi `InvoicePdfService`/`ThermalBillPrinterService` in hóa đơn và làm mới giỏ hàng.

---

## 3.5. Đối chiếu và Thiết kế Cơ sở dữ liệu

### 3.5.1. Kết quả đối chiếu giữa tài liệu thiết kế với Model và Migration thực tế
Khi đối chiếu hai tài liệu thiết kế hiện có (`docs/Database_Design_ERD.pdf` — phiên bản 2.0 gồm 20 bảng SQL Server và `docs/database.md`) với mã nguồn thực tế trong `Backend/Infrastructure/Persistence/AppDbContext.cs`, `Backend/Domain/Entities/` và `Backend/Migrations/`, nhóm ghi nhận các điểm sai khác quan trọng sau:

1. **Tình trạng `docs/database.md`**: Tệp hiện đang trống (0 KB), chưa có nội dung mô tả bảng dữ liệu; do đó cần chuẩn hóa lại toàn bộ đặc tả bảng trong mục này.
2. **Phạm vi thực thể (20 bảng trong PDF so với 31 `DbSet` trong `AppDbContext`)**:
   - **Các bảng mới bổ sung trong code thực tế chưa có ở ERD PDF V2.0**: `InventoryBatches` (quản lý lô hàng & hạn dùng FEFO tách riêng khỏi `ImportDetail`), `Employees`, `Shifts`, `ShiftSessions`, `Attendances` (quản lý ca trực & chấm công thu ngân), `StockAudits`, `StockAuditDetails` (kiểm kê kho), `ImportInvoices`, `ImportInvoiceItems`, `ProductCategories`, `ProductSuppliers`, `ProductUnitConversions`, `PaymentTransactions`, `AuditLogs`.
   - **Các bảng có trong ERD PDF V2.0 nhưng chưa khai báo thành `DbSet` riêng ở `AppDbContext`**: `Branch` (hiện dùng `BranchId` dạng khóa số nguyên mặc định = 1), `StockTransfer`, `AIReport` (chức năng AI hiện dùng DTO và Cache thay cho bảng tĩnh).
3. **Sai khác về trường dữ liệu & kiểu dữ liệu giữa PDF (SQL Server DDL) và Entity/Migration (.NET EF Core)**:
   - Bảng `User`: Entity `User.cs` bổ sung thêm `RefreshToken`, `RefreshTokenExpiryTime`, `IsOnline`, `LastLoginAt`, `ManagerPin`.
   - Bảng `ImportReceipt`: PDF dùng tên cột `EmployeeId`, `ImportDate`, không có `ReceiptCode`; thực tế trong `ImportReceipt.cs` dùng `ReceiptCode` (`IMP-yyyyMMdd-xxxx`), `ImportedByUserId`, `Status` (`ImportStatus`) và `Note`.
   - Bảng `ImportDetail`: PDF dùng `ImportPrice`, `ExpiryDate NOT NULL`; thực tế trong `ImportDetail.cs` dùng `CostPrice`, `ExpiryDate` kiểu `DateOnly?` (cho phép null) và bổ sung cột `SubTotal`.
   - Bảng `Order`: `Order.cs` bổ sung `ShiftSessionId`, `CancelledAt`, `CancelledByUserId`, `ManagerApprovedByUserId`, `CancelReason` phục vụ quy trình hủy đơn/hoàn trả có duyệt PIN quản lý.
   - Bảng `Promotion`: `Promotion.cs` mở rộng mạnh từ giảm giá đơn giản sang `PromotionCode`, `DiscountType` (`Percentage`, `FixedAmount`, `BuyXGetY`, `CategoryDiscount`, `QuantityTier`), `TriggerProductId`, `TargetProductId`, `RequiredQuantity`, `GiftQuantity`.

### 3.5.2. Bảng mô tả cấu trúc các bảng cơ sở dữ liệu chính (theo Entity & Migration thực tế)

#### 1. Bảng `Users` (Tài khoản hệ thống — `User.cs`)
| Tên trường | Kiểu dữ liệu (C# / DB) | Khóa | Ràng buộc | Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- |
| `UserId` | `int` / `INT IDENTITY` | **PK** | NOT NULL | Mã định danh người dùng duy nhất |
| `Username` | `string` / `NVARCHAR(50)` | **UK** | NOT NULL, UNIQUE | Tên đăng nhập hệ thống |
| `PasswordHash` | `string` / `NVARCHAR(255)` | | NOT NULL | Mật khẩu đã băm bằng BCrypt |
| `FullName` | `string` / `NVARCHAR(100)` | | NOT NULL | Họ và tên đầy đủ |
| `Email` | `string` / `NVARCHAR(100)` | **UK** | NOT NULL, UNIQUE | Địa chỉ email |
| `Role` | `UserRole` / `TINYINT` | | NOT NULL | Vai trò: Admin, Manager, Staff, Customer |
| `Status` | `UserStatus` / `TINYINT` | | DEFAULT Active | Trạng thái hoạt động hoặc bị khóa |
| `BranchId` | `int?` / `INT` | | NULL | Mã chi nhánh làm việc |
| `RefreshToken` | `string?` / `NVARCHAR(MAX)` | | NULL | Token làm mới phiên JWT |
| `ManagerPin` | `string?` / `NVARCHAR(20)` | | DEFAULT "123456" | Mã PIN duyệt thao tác nhạy cảm tại POS |

#### 2. Bảng `Products` (Sản phẩm — `Product.cs`)
| Tên trường | Kiểu dữ liệu (C# / DB) | Khóa | Ràng buộc | Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- |
| `ProductId` | `int` / `INT IDENTITY` | **PK** | NOT NULL | Mã định danh sản phẩm |
| `ProductName` | `string` / `NVARCHAR(150)` | | NOT NULL | Tên sản phẩm hiển thị |
| `Barcode` | `string` / `NVARCHAR(50)` | **UK** | NOT NULL, UNIQUE | Mã vạch quét tại POS |
| `CategoryId` | `int` / `INT` | **FK** | NOT NULL | Tham chiếu `Categories(CategoryId)` |
| `SupplierId` | `int?` / `INT` | **FK** | NULL | Tham chiếu `Suppliers(SupplierId)` (NCC chính) |
| `Price` | `decimal` / `DECIMAL(18,2)` | | NOT NULL, >= 0 | Giá bán niêm yết |
| `CostPrice` | `decimal?` / `DECIMAL(18,2)` | | NULL, >= 0 | Giá vốn nhập hàng |
| `Unit` | `string` / `NVARCHAR(20)` | | NOT NULL | Đơn vị tính cơ bản (chai, hộp, kg...) |
| `Status` | `ProductStatus` / `TINYINT` | | DEFAULT Active | Trạng thái kinh doanh |

#### 3. Bảng `Inventories` & `InventoryBatches` (Tồn kho & Lô hạn sử dụng)
| Bảng | Tên trường | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `Inventories` | `InventoryId` | `int` | **PK** | NOT NULL | Mã bản ghi tồn kho tổng hợp |
| `Inventories` | `ProductId`, `BranchId` | `int` | **FK, UK** | UNIQUE(ProductId, BranchId) | Xác định tồn kho theo sản phẩm & chi nhánh |
| `Inventories` | `QuantityInStock` | `int` | | DEFAULT 0, >= 0 | Tổng số lượng tồn kho hiện tại |
| `Inventories` | `MinStockLevel` | `int` | | DEFAULT 5, >= 0 | Ngưỡng cảnh báo sắp hết hàng |
| `InventoryBatches` | `BatchId` | `int` | **PK** | NOT NULL | Mã lô hàng nhập kho |
| `InventoryBatches` | `ProductId`, `BranchId` | `int` | **FK** | NOT NULL | Liên kết sản phẩm & chi nhánh của lô |
| `InventoryBatches` | `Quantity` | `int` | | NOT NULL, >= 0 | Số lượng còn lại của riêng lô hàng |
| `InventoryBatches` | `ExpiryDate` | `DateOnly?` | | NULL | Hạn sử dụng phục vụ xuất kho FEFO |

#### 4. Bảng `ImportReceipts` & `ImportDetails` (Phiếu nhập kho — `ImportReceipt.cs`, `ImportDetail.cs`)
| Bảng | Tên trường | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `ImportReceipts` | `ImportReceiptId` | `int` | **PK** | NOT NULL | Mã phiếu nhập hàng |
| `ImportReceipts` | `ReceiptCode` | `string` | **UK** | NOT NULL, UNIQUE | Mã chứng từ `IMP-yyyyMMdd-xxxx` |
| `ImportReceipts` | `SupplierId` | `int` | **FK** | NOT NULL | Tham chiếu `Suppliers(SupplierId)` |
| `ImportReceipts` | `ImportedByUserId` | `int` | **FK** | NOT NULL | Tham chiếu `Users(UserId)` (Người lập phiếu) |
| `ImportReceipts` | `Status` | `ImportStatus` | | DEFAULT Draft | Trạng thái: Draft, Confirmed, Cancelled |
| `ImportReceipts` | `TotalAmount` | `decimal` | | DEFAULT 0 | Tổng giá trị phiếu nhập |
| `ImportDetails` | `ImportDetailId` | `int` | **PK** | NOT NULL | Mã dòng chi tiết nhập |
| `ImportDetails` | `ImportReceiptId` | `int` | **FK** | NOT NULL, CASCADE | Tham chiếu `ImportReceipts(ImportReceiptId)` |
| `ImportDetails` | `ProductId` | `int` | **FK** | NOT NULL | Tham chiếu `Products(ProductId)` |
| `ImportDetails` | `Quantity`, `CostPrice` | `int`, `decimal` | | Qty > 0, Cost >= 0 | Số lượng và đơn giá nhập |
| `ImportDetails` | `ExpiryDate` | `DateOnly?` | | NULL | Hạn sử dụng lô nhập (kiểm tra >= +7 ngày) |

#### 5. Bảng `Orders`, `OrderDetails` & `Payments` (Bán hàng & Thanh toán)
| Bảng | Tên trường | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `Orders` | `OrderId` | `int` | **PK** | NOT NULL | Mã hóa đơn bán hàng |
| `Orders` | `EmployeeId` | `int` | **FK** | NOT NULL | Tham chiếu `Users(UserId)` (Thu ngân) |
| `Orders` | `CustomerId` | `int?` | **FK** | NULL | Tham chiếu `Customers(CustomerId)` (nếu có) |
| `Orders` | `VoucherId` | `int?` | **FK** | NULL | Tham chiếu `Vouchers(VoucherId)` |
| `Orders` | `TotalAmount`, `DiscountAmount`, `FinalAmount` | `decimal` | | >= 0 | Tổng tiền hàng, tiền giảm và thực thu |
| `Orders` | `Status` | `OrderStatus` | | DEFAULT Completed | Trạng thái đơn: Completed, Cancelled... |
| `OrderDetails` | `OrderDetailId` | `int` | **PK** | NOT NULL | Mã dòng chi tiết hóa đơn |
| `OrderDetails` | `OrderId`, `ProductId` | `int` | **FK** | NOT NULL | Liên kết hóa đơn và sản phẩm |
| `OrderDetails` | `Quantity`, `UnitPrice`, `SubTotal` | `int`, `decimal` | | Qty > 0 | Số lượng bán, đơn giá và thành tiền |
| `Payments` | `PaymentId` | `int` | **PK** | NOT NULL | Mã giao dịch thanh toán |
| `Payments` | `OrderId` | `int` | **FK** | NOT NULL, CASCADE | Tham chiếu `Orders(OrderId)` |
| `Payments` | `PaymentMethod`, `AmountPaid` | `PaymentMethod`, `decimal` | | >= 0 | Phương thức (Tiền mặt/QR/Thẻ) và số tiền |

---

## Danh mục 9 Sơ đồ hệ thống bàn giao (KH01–KH09)

### Hình 3.1 (KH01): Sơ đồ Use Case tổng quát hệ thống Smart SuperMarket
- **Mã hình:** `KH01`
- **Mục chèn:** Mục 3.3
- **Nguồn:** `Phân tích phân quyền thực tế từ LoginForm.cs, MainForm.cs, EmployeeMainForm.cs và Backend Controllers` (`SoDoGoc/KH01_UseCase_TongQuat.mmd`, `Hinh/KH01.svg`)
- **Giải thích:** Sơ đồ thể hiện ba tác nhân chính trong ứng dụng WinForms là Admin, Manager và Staff cùng năm nhóm chức năng cốt lõi được phân tách theo vai trò JWT. Staff tập trung vào nghiệp vụ bán hàng tại quầy (POS), thanh toán và in hóa đơn; trong khi Manager và Admin đảm nhiệm quản lý danh mục, nhập kho, kiểm kê, thống kê báo cáo và AI Copilot.

### Hình 3.2 (KH02): Sơ đồ Activity quy trình CRUD và kiểm tra dữ liệu chung
- **Mã hình:** `KH02`
- **Mục chèn:** Mục 3.3
- **Nguồn:** `Quy trình chuẩn hóa từ ProductsView.cs, CategoriesView.cs, SuppliersView.cs, CustomersView.cs` (`SoDoGoc/KH02_Activity_CRUD_Chung.mmd`, `Hinh/KH02.svg`)
- **Giải thích:** Sơ đồ mô tả luồng xử lý thống nhất cho các thao tác Thêm, Sửa, Xóa và Tìm kiếm/Lọc trên giao diện WinForms. Dữ liệu đầu vào luôn được kiểm tra hợp lệ tại client trước khi gửi HTTP Request kèm JWT Token lên Backend API và cập nhật lại DataGridView khi nhận phản hồi 2xx.

### Hình 3.3 (KH03): Sơ đồ Activity quy trình nhập hàng và cập nhật kho
- **Mã hình:** `KH03`
- **Mục chèn:** Mục 3.3
- **Nguồn:** `CreateImportReceiptForm.cs và ImportReceiptService.cs` (`SoDoGoc/KH03_Activity_NhapHang.mmd`, `Hinh/KH03.svg`)
- **Giải thích:** Quy trình nhập hàng bắt đầu bằng việc kiểm tra quyền Admin/Manager, sau đó khởi tạo phiếu nháp (Draft), thêm từng dòng sản phẩm và kiểm tra điều kiện hạn sử dụng (ít nhất 7 ngày so với ngày hiện tại). Khi người dùng xác nhận phiếu, hệ thống tự động cộng số lượng vào Inventory, tạo lô InventoryBatch và ghi lịch sử StockHistory.

### Hình 3.4 (KH04): Sơ đồ Activity quy trình bán hàng POS và thanh toán
- **Mã hình:** `KH04`
- **Mục chèn:** Mục 3.3
- **Nguồn:** `PosScanView.cs và OrderService.cs` (`SoDoGoc/KH04_Activity_BanHang.mmd`, `Hinh/KH04.svg`)
- **Giải thích:** Sơ đồ biểu diễn luồng bán hàng tại quầy từ bước quét mã vạch, kiểm tra tồn kho tức thời, áp dụng khuyến mãi/voucher đến bước chọn phương thức thanh toán (Tiền mặt hoặc VietQR). Nếu Backend xác nhận đủ tồn kho, hệ thống trừ kho theo nguyên tắc FEFO, lưu hóa đơn, cộng điểm thành viên và xuất hóa đơn PDF/hóa đơn nhiệt.

### Hình 3.5 (KH05): Sơ đồ Sequence tương tác nghiệp vụ nhập hàng
- **Mã hình:** `KH05`
- **Mục chèn:** Mục 3.4
- **Nguồn:** `CreateImportReceiptForm.cs → ImportReceiptController.cs → ImportReceiptService.cs → AppDbContext.cs` (`SoDoGoc/KH05_Sequence_NhapHang.mmd`, `Hinh/KH05.svg`)
- **Giải thích:** Sơ đồ tuần tự làm rõ chuỗi lời gọi phương thức giữa giao diện WinForms và các tầng Backend khi lập phiếu nhập. Mọi thay đổi số lượng tồn kho và lô hàng chỉ được thực hiện đồng bộ ở bước ConfirmImportReceiptAsync thông qua InventoryService.

### Hình 3.6 (KH06): Sơ đồ Sequence tương tác nghiệp vụ bán hàng POS
- **Mã hình:** `KH06`
- **Mục chèn:** Mục 3.4
- **Nguồn:** `PosScanView.cs → OrderController.cs → OrderService.cs → InventoryRepository.cs → AppDbContext.cs` (`SoDoGoc/KH06_Sequence_BanHang.mmd`, `Hinh/KH06.svg`)
- **Giải thích:** Sơ đồ minh họa trình tự xử lý giao dịch bán hàng thực tế từ khi thu ngân bấm thanh toán đến khi lưu xuống CSDL. OrderService.CreateOrderAsync thực hiện kiểm tra tồn kho theo chi nhánh, áp dụng giảm giá, trừ lô FEFO và trả về OrderDto để client tiến hành in hóa đơn.

### Hình 3.7 (KH07): Sơ đồ lớp (Class Diagram) các thực thể nghiệp vụ chính
- **Mã hình:** `KH07`
- **Mục chèn:** Mục 3.4 & 3.5
- **Nguồn:** `Backend/Domain/Entities/*.cs (User, Customer, Product, Inventory, ImportReceipt, Order, Payment...)` (`SoDoGoc/KH07_ClassDiagram.mmd`, `Hinh/KH07.svg`)
- **Giải thích:** Sơ đồ lớp tổng hợp 12 thực thể cốt lõi trong tầng Domain của dự án cùng thuộc tính và mối quan hệ liên kết. Trong đó, Product đóng vai trò trung tâm kết nối giữa danh mục, nhà cung cấp, tồn kho theo lô (InventoryBatch), chi tiết nhập hàng và chi tiết hóa đơn bán.

### Hình 3.8 (KH08): Sơ đồ kiến trúc tổng thể hệ thống Smart SuperMarket
- **Mã hình:** `KH08`
- **Mục chèn:** Mục 3.4
- **Nguồn:** `Desktop/.NET 10 WinForms, Backend/ASP.NET Core, Infrastructure/DependencyInjection.cs` (`SoDoGoc/KH08_KienTruc_TongThe.mmd`, `Hinh/KH08.svg`)
- **Giải thích:** Sơ đồ mô tả kiến trúc phân tầng Client-Server của hệ thống: Desktop WinForms giao tiếp với Backend ASP.NET Core (.NET 10) qua giao thức HTTPS/REST JSON có xác thực JWT Bearer. Tầng Backend tổ chức theo mô hình Controller → Service → Repository → EF Core AppDbContext, kết hợp Redis Cache, LLM Gateway và xuất file Excel/PDF tại client.

### Hình 3.9 (KH09): Sơ đồ thực thể kết hợp (ERD) cơ sở dữ liệu cập nhật theo Code thực tế
- **Mã hình:** `KH09`
- **Mục chèn:** Mục 3.5
- **Nguồn:** `Đối chiếu docs/Database_Design_ERD.pdf với AppDbContext.cs và Backend/Migrations/` (`SoDoGoc/KH09_ERD.mmd`, `Hinh/KH09.svg`)
- **Giải thích:** Sơ đồ ERD chuẩn hóa thể hiện các bảng chính, khóa chính (PK), khóa ngoại (FK), khóa duy nhất (UK) và bản số quan hệ đã được đối chiếu với EF Core Model hiện hành. Đặc biệt, mô hình thực tế bổ sung bảng InventoryBatch phục vụ quản lý lô và hạn sử dụng FEFO song hành cùng bảng Inventory.

