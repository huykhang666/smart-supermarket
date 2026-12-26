# WORKFLOW: QUY TRÌNH THAO TÁC GIỎ HÀNG (CART INJECTION WORKFLOW)

```mermaid
flowchart TD
    Click([Khách bấm 'Chọn sản phẩm / mâm này' hoặc chat yêu cầu]) --> Ctrl[AiController / AiRetailController]
    Ctrl --> Orch[AgentOrchestrator]
    Orch --> CartAgent[CartAgent]
    CartAgent --> Dispatcher[ToolDispatcher]
    Dispatcher --> CartTool[CartTool.AddToCartAsync]
    CartTool --> OrderSvc[OrderService]
    OrderSvc --> OrderRepo[OrderRepository]
    OrderRepo --> DB[(PostgreSQL 16 - CartItems)]
    
    DB -.->|Ghi nhận thành công| OrderSvc
    OrderSvc -.-> CartAgent
    CartAgent --> Notif[Thông báo: 'Đã thêm sản phẩm vào giỏ hàng thành công!']
    Notif --> UI[Cập nhật số lượng giỏ hàng góc phải màn hình]
```

---

## Các Bước Thực Thi Chi Tiết

1. **Trích xuất thông tin sản phẩm**:
   - Trường hợp **Hàng bán lẻ tiêu dùng (Retail)**: Nhận `ProductId`, số lượng và đơn giá của thiết bị gia dụng (nồi cơm, chảo...), hóa phẩm (can nước giặt, nước rửa chén...) hoặc đồ cá nhân được chọn.
   - Trường hợp **Combo rổ hàng thực phẩm (Fresh Grocery Basket)**: Nhận danh sách toàn bộ sản phẩm kèm số lượng từ thẻ combo hoặc modal tùy chỉnh danh sách sản phẩm.
2. **Kiểm tra tồn kho thời gian thực**:
   - Gọi `InventoryTool.CheckStockAsync()` đảm bảo các sản phẩm còn đủ số lượng bán ngay tại thời điểm khách bấm nút thêm giỏ.
3. **Nạp vào CSDL Giỏ hàng**:
   - Ghi các bản ghi vào bảng `CartItems` trong PostgreSQL gắn liền với `SessionId` / `CustomerId` của khách hàng.
4. **Phản hồi người dùng**:
   - Cập nhật huy hiệu (badge) số lượng sản phẩm trên icon Giỏ hàng trên thanh Header.
   - Hiển thị toast thông báo và gợi ý nút *"Xem giỏ hàng →"* để tiến hành thanh toán hoặc kiểm tra mã giảm giá.
