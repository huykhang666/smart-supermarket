# 06_Workflow.md

# AI Shopping Concierge: End-to-End Workflows

Version: 2.0 (Omni-category Supermarket & Retail-First)

---

## 1. LUỒNG ĐIỀU PHỐI TỔNG QUÁT (GLOBAL ORCHESTRATION PIPELINE)

```mermaid
flowchart TD
    User([Người dùng gửi tin nhắn]) --> Context[Tải Conversation Context từ Redis]
    Context --> Intent[Phân tích Intent & Thực thể]
    
    Intent --> IsCart{Hành động Giỏ hàng?}
    IsCart -- Có --> CartFlow[Quy trình Giỏ hàng: CartAgent & CartTool]
    
    IsCart -- Không --> IsFAQ{Chính sách / FAQ?}
    IsFAQ -- Có --> FAQFlow[Tra cứu KnowledgeBase: Đổi trả, Bảo hành, Thành viên]
    
    IsFAQ -- Không --> IsRetail{Hỏi về Vật dụng / Gia dụng / Hóa phẩm?}
    IsRetail -- Có --> RetailFlow[Quy trình Retail Shopping Intelligence]
    
    IsRetail -- Không --> IsMeal{Có từ khóa Món ăn / Nấu nướng?}
    IsMeal -- Có --> MealFlow[Quy trình Meal & Grocery Planning]
    
    IsMeal -- Không --> FallbackFlow[Clarification Fallback: Hỏi rõ nhu cầu]
    
    RetailFlow --> UpdateCtx[Cập nhật Conversation State vào Redis]
    MealFlow --> UpdateCtx
    CartFlow --> UpdateCtx
    FAQFlow --> Render[Render phản hồi trực quan]
    UpdateCtx --> Render
    Render --> UserResponse([Gửi câu trả lời về Client])
```

---

## 2. QUY TRÌNH 1: RETAIL SHOPPING INTELLIGENCE (TƯ VẤN SẢN PHẨM BÁCH HÓA)

*Áp dụng khi người dùng hỏi mua thiết bị gia dụng, đồ dùng nhà bếp, hóa mỹ phẩm, đồ chăm sóc cá nhân, đồ mẹ & bé, giấy vệ sinh, quần áo...*

### Các Intent chính:
1. `ProductRecommendation`: Hỏi mua sản phẩm cụ thể (*"nồi cơm điện loại nào tốt"*, *"mua dầu gội nào ổn"*).
2. `BudgetShopping`: Tìm kiếm theo giới hạn ngân sách (*"có nồi cơm 500k không"*, *"mua chảo dưới 300k"*).
3. `DurableProductSearch`: Tìm sản phẩm bền bỉ, dùng lâu dài (*"nồi cơm nào dùng bền"*, *"chảo chống dính loại nào bền"*).
4. `ValueForMoneyShopping`: Tìm sản phẩm tiết kiệm, đáng tiền nhất (*"nước rửa chén nào tiết kiệm mà tốt"*, *"giấy vệ sinh loại nào đáng tiền"*).
5. `TierComparison`: So sánh giữa các phân khúc (*"nên mua loại rẻ hay loại cao cấp"*).

### Các bước xử lý chi tiết:
1. **Trích xuất thông số**:
   - `Category`: Đồ dùng gia đình / Hóa phẩm / Chăm sóc cá nhân / v.v.
   - `Keyword`: Tên sản phẩm cần tìm.
   - `BudgetLimit`: Số tiền tối đa (nếu có).
   - `Criteria`: Độ bền (`durable`), Giá rẻ (`cheap`), Đáng tiền (`value`).
2. **Gọi Tool**:
   - `ProductTool.SearchProducts(category, keyword, maxPrice)`
   - `InventoryTool.CheckStock(productIds)`
   - `PromotionTool.GetDiscounts(productIds)`
3. **Phân tích và Xếp hạng Phân khúc**:
   - Nhóm kết quả thành 3 phân khúc: **Budget (Tiết kiệm)**, **Best Value (Đáng tiền nhất)**, **Durable/Premium (Bền bỉ/Cao cấp)**.
   - Tính toán đơn giá quy chuẩn (giá/lít, giá/kg, giá/cuộn).
   - Đánh giá trade-off (ưu điểm, nhược điểm từng loại).
4. **Trả kết quả**:
   - Trả thẻ card sản phẩm kèm phân tích rõ ràng, nút bấm thêm vào giỏ hàng.

---

## 3. QUY TRÌNH 2: FRESH GROCERY BASKET PLANNING (TƯ VẤN RỔ HÀNG THỰC PHẨM TƯƠI SỐNG)

*Kích hoạt khi khách hàng cần tư vấn gom mua thực phẩm tươi sống, rau củ quả, thịt cá theo ngân sách.*

### Các Intent cập nhật trạng thái:
1. `CreatePlan`: Bắt đầu lên combo rổ hàng mới (*"Có 300k, cần mua thịt bò và rau củ làm lẩu cho 4 người"*).
   - Gọi `RecipeTool` $\rightarrow$ `InventoryTool` $\rightarrow$ `PromotionTool` $\rightarrow$ `BudgetTool`.
   - Sinh các phương án rổ hàng (Tiết kiệm, Tiêu chuẩn, Cao cấp).
2. `ReplaceIngredient`: Đổi một nguyên liệu cụ thể (*"Đổi bò Úc thành bò ta"*).
   - Giữ nguyên toàn bộ giỏ hàng, chỉ đổi mã hàng của sản phẩm yêu cầu.
   - Tính lại tổng tiền và kiểm tra tính khả thi của ngân sách.
3. `RemoveIngredient`: Bỏ một nguyên liệu (*"Bỏ nấm"*).
   - Xóa nguyên liệu khỏi danh sách, tính lại tiền. Nếu nguyên liệu bắt buộc, đề xuất món thay thế.
4. `UpdateBudget`: Đổi mức ngân sách (*"Giảm còn 250k"*).
   - Chạy lại thuật toán tối ưu ngân sách, ưu tiên các option $\le 250k$.

---

## 4. QUY TRÌNH 3: CART ACTION (THAO TÁC GIỎ HÀNG)

*Áp dụng khi khách hàng muốn chốt sản phẩm vào giỏ.*

1. **Khách chat**: *"Thêm nồi cơm này vào giỏ"* hoặc *"Thêm tất cả vào giỏ"*.
2. `CartAgent` trích xuất `ProductId` và số lượng từ context đang thảo luận.
3. Gọi `CartTool.AddToCart(items)`.
4. Gọi `CartTool.EstimateCart(cartId)` để cập nhật tổng tiền sau voucher.
5. Phản hồi xác nhận đã thêm thành công, hiển thị tổng tiền giỏ hàng hiện tại và link mở `/cart`.

---

## 5. QUY TRÌNH 4: CHÍNH SÁCH BẢO HÀNH & ĐỔI TRẢ (STORE POLICY / FAQ)

- **Hàng gia dụng & Thiết bị** (Nồi cơm, ấm siêu tốc, bếp từ):
  - Hỗ trợ đổi mới trong 7 ngày nếu lỗi nhà sản xuất.
  - Bảo hành chính hãng 12 - 24 tháng theo phiếu bảo hành kèm theo.
- **Hàng hóa phẩm & Đồ dùng sinh hoạt**:
  - Đổi trả trong 48 giờ nếu bao bì bị rách, xì nổ khi giao.
- **Hàng thực phẩm tươi sống**:
  - Khiếu nại và đổi trả trong 24 giờ kèm ảnh chụp hóa đơn.
