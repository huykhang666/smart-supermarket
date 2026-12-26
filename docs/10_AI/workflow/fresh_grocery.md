# WORKFLOW: QUY TRÌNH MUA SẮM RỔ HÀNG THỰC PHẨM & HÀNG TƯƠI SỐNG (FRESH GROCERY & BASKET WORKFLOW)

> [!IMPORTANT]
> **Định vị nghiệp vụ**: AI đóng vai trò **Nhân viên Tư vấn Quầy Thực phẩm & Hàng Bách hóa Siêu thị**, tuyệt đối không đóng vai sách dạy nấu ăn hay đầu bếp.
> Trọng tâm của quy trình là **sản phẩm đang có tại siêu thị**: chủng loại thịt, cá, rau củ, xuất xứ, hạn sử dụng theo lô, tình trạng tồn kho, chính sách Flash Sale và tối ưu giỏ hàng theo ngân sách của khách.

```mermaid
flowchart TD
    Customer([Khách yêu cầu mua thực phẩm / đồ tươi]) --> Ctrl[AiController / AiRetailController]
    Ctrl --> Router[IntentRouter: FreshGroceryBasket]
    Router --> ShopAgent[ShoppingAgent]
    
    ShopAgent --> ProdTool[ProductTool: Tra cứu mã thịt, cá, rau củ theo kho]
    ShopAgent --> InvTool[InventoryTool: Kiểm tra lô hàng & ngày hết hạn]
    ShopAgent --> PromoTool[PromotionTool: Quét lô cận date giảm 30% - 50%]
    ShopAgent --> BudTool[BudgetAgent: Cân đối tổng tiền theo ngân sách khách đưa]
    
    ProdTool --> QueryDB[(PostgreSQL 16: Products Cat 9, 4, 5, 10)]
    InvTool --> QueryBatches[(PostgreSQL 16: InventoryBatches)]
    
    ShopAgent --> Synth[ShoppingAgent: Tổng hợp Combo rổ hàng thực phẩm thực tế]
    Synth --> Ctrl
    Ctrl --> UI[Hiển thị danh sách sản phẩm tươi sạch kèm đơn giá & nút Thêm Giỏ]
```

---

## Các Bước Thực Thi Chi Tiết

1. **Tiếp nhận nhu cầu mặt hàng & Ngân sách**:
   - Trích xuất nhóm thực phẩm khách cần (ví dụ: thịt heo, thịt bò, tôm cá, trứng, rau củ, gia vị...).
   - Trích xuất ngân sách mong muốn (nếu khách có đưa ra) hoặc trọng lượng mong muốn (500g, 1kg...).
2. **Truy vấn danh mục sản phẩm có thật trong kho**:
   - Gọi `ProductTool` tra cứu các mã sản phẩm thuộc Category 9 (Thịt, cá, trứng), Category 4 (Rau củ quả), Category 5 (Gia vị), Category 10 (Đồ ăn liền).
3. **Kiểm tra lô hàng & hạn sử dụng (Shelf-life & Batch Status)**:
   - Gọi `InventoryTool` kiểm tra từng lô hàng đang lưu kho:
     - Lô tươi mới nhập sáng nay: Date xa, bán đúng giá niêm yết.
     - Lô còn 1 - 3 ngày: Tự động áp dụng giá **Flash Sale giải cứu thực phẩm (giảm 30% - 50%)** giúp khách tiết kiệm chi phí.
4. **Cân đối rổ hàng theo ngân sách khách chỉ định**:
   - `BudgetAgent` tính toán sao cho tổng tiền combo $\le \text{targetBudget}$ của khách.
   - Nếu khách chọn nguyên liệu đắt tiền vượt quá ngân sách, gợi ý mặt hàng thay thế tương đương (ví dụ: thay bò ngoại bằng bò ta hoặc thịt nạc heo tươi).
5. **Nạp rổ hàng vào Giỏ hàng**:
   - Hiển thị danh sách thẻ sản phẩm rõ ràng, kèm hình ảnh, hạn date, đơn giá.
   - Hỗ trợ nút *"Thêm tất cả vào giỏ"* để nạp trực tiếp danh sách mã hàng vào bảng `CartItems`.
