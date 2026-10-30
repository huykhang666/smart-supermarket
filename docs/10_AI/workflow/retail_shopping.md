# WORKFLOW: RETAIL SHOPPING INTELLIGENCE (TƯ VẤN SẢN PHẨM BÁCH HÓA)

---

## 1. MỤC TIÊU NGHIỆP VỤ
Tư vấn cho khách hàng tìm kiếm, so sánh và chọn mua các mặt hàng thiết yếu trong siêu thị:
- **Thiết bị gia dụng & Đồ dùng nhà bếp**: Nồi cơm điện, chảo chống dính, bình đun siêu tốc, hộp thủy tinh, máy xay, dao thớt...
- **Hóa mỹ phẩm & Giặt xả**: Nước giặt, nước xả vải, nước rửa chén, nước lau sàn...
- **Chăm sóc cá nhân & Mẹ bé**: Dầu gội, sữa tắm, kem đánh răng, giấy vệ sinh, tã bỉm em bé...
- **Vật dụng gia đình & May mặc**: Khăn lau, móc treo, dép đi trong nhà, tất vớ, túi rác...

---

## 2. QUY TRÌNH THỰC THI 5 BƯỚC

```mermaid
sequenceDiagram
    autonumber
    actor Customer as Khách hàng
    participant Web as Web Chat UI
    participant Orchestrator as AgentOrchestrator
    participant Shopping as ShoppingAgent
    participant ProductTool as ProductTool
    participant InventoryTool as InventoryTool
    participant PromotionTool as PromotionTool

    Customer->>Web: "Có nồi cơm điện nào tầm 500k dùng bền không?"
    Web->>Orchestrator: Gửi message + SessionId
    Orchestrator->>Shopping: Route Intent: RetailShopping / BudgetShopping
    Shopping->>ProductTool: SearchProducts(Category=GiaDung, MaxPrice=500000, Criteria=durable)
    ProductTool-->>Shopping: Danh sách sản phẩm thỏa điều kiện
    Shopping->>InventoryTool: CheckStock(productIds)
    InventoryTool-->>Shopping: Tồn kho thực tế
    Shopping->>PromotionTool: GetActiveDiscounts(productIds)
    PromotionTool-->>Shopping: Khuyến mãi khả dụng
    Shopping->>Shopping: Phân loại 3 Tier: Budget, Best Value, Durable/Premium
    Shopping-->>Orchestrator: Kết quả tư vấn có cấu trúc
    Orchestrator-->>Web: Trả về thẻ sản phẩm + phân tích ưu/nhược điểm
    Web-->>Customer: Hiển thị giao diện trực quan
```

---

## 3. CÁC TIÊU CHÍ SO SÁNH PHÂN KHÚC (TIERS)

Khi khách hàng hỏi tư vấn sản phẩm, AI luôn phân tích theo 3 góc nhìn:

1. **Phân khúc Giá rẻ / Tiết kiệm (Budget Tier)**:
   - *Đặc điểm*: Giá mềm nhất, dung tích vừa phải hoặc thương hiệu phổ thông.
   - *Ưu điểm*: Vừa túi tiền, giải quyết ngay nhu cầu tức thời.
   - *Nhược điểm*: Tính năng cơ bản, vật liệu tiêu chuẩn.
2. **Phân khúc Hợp túi tiền / Đáng tiền nhất (Best Value Tier - Khuyên dùng)**:
   - *Đặc điểm*: Bán chạy nhất, tỷ lệ đánh giá tốt cao.
   - *Ưu điểm*: Cân bằng hoàn hảo giữa chi phí và độ bền, thương hiệu uy tín.
3. **Phân khúc Bền bỉ / Cao cấp (Durable / Premium Tier)**:
   - *Đặc điểm*: Vật liệu cao cấp (Inox 304, lòng nồi niêu chống dính đá hoa cương, nhựa kháng khuẩn), bảo hành 12 - 24 tháng.
   - *Ưu điểm*: Dùng nhiều năm không hỏng, tiết kiệm điện năng hoặc bảo vệ sức khỏe tối đa.

---

## 4. QUY TẮC ĐƠN GIÁ QUY CHUẨN (UNIT PRICE)
Đối với hàng tiêu dùng tiêu hao nhanh (Hóa phẩm, Giấy, Sữa):
- AI tự động tính toán đơn giá theo đơn vị chuẩn:
  - Nước giặt / Nước rửa chén: `giá / lít` hoặc `giá / kg`.
  - Giấy vệ sinh: `giá / cuộn` hoặc `giá / 100 tờ`.
- Luôn chỉ ra sự chênh lệch: *"Mua can nước rửa chén 3.6kg tiết kiệm 20% so với mua 3 chai 750ml"*.
