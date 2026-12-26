# KNOWLEDGE BASE: QUY TẮC CHIẾT KHẤU & FLASH SALE (DISCOUNT RULES)

> **Mục đích**: Làm nguồn chân lý bất biến (Ground Truth Knowledge Base) cho `PromotionAgent`, `InventoryAgent` và `BudgetAgent`. AI bắt buộc phải tra cứu và tuân thủ các quy tắc này, tuyệt đối không được tự ý suy đoán mức giảm giá.

---

## 1. QUY TẮC GIẢI CỨU HÀNG TƯƠI SỐNG CẬN DATE (SHELF-LIFE RESCUE)

Áp dụng cho các mặt hàng thuộc nhóm thực phẩm tươi sống có hạn sử dụng ngắn: Thịt tươi (Category 9), Cá tươi (Category 9), Rau lá & Nấm tươi (Category 4).

| Hạn Sử Dụng Còn Lại (Shelf-Life) | Mức Giảm Giá (Discount) | Khung Giờ Kích Hoạt | Mục Tiêu Bán Hàng |
|---|---|---|---|
| **$\le$ 3 ngày** | **Giảm 30%** so với giá niêm yết | Sau 16:00 hàng ngày | Kích cầu mua sắm thực phẩm tươi, giải phóng tồn kho |
| **$\le$ 1 ngày** | **Giảm 50%** so với giá niêm yết | Cả ngày (Flash Sale xả kho) | Thanh lý dứt điểm lô hàng trước 21:00, tránh lãng phí hủy hàng |
| **> 3 ngày** | **0%** (Giá niêm yết chuẩn) | Giờ mở cửa bình thường | Đảm bảo biên lợi nhuận tiêu chuẩn siêu thị |

### Công thức tính giá Flash Sale
$$\text{FinalPrice} = \begin{cases} 
\text{UnitPrice} \times 0.50, & \text{nếu } \text{RemainingDays} \le 1 \\
\text{UnitPrice} \times 0.70, & \text{nếu } 1 < \text{RemainingDays} \le 3 \\
\text{UnitPrice}, & \text{nếu } \text{RemainingDays} > 3
\end{cases}$$

---

## 2. QUY TẮC VOUCHER NGÀNH HÀNG (CATEGORY VOUCHERS)

- **Mã `APPLIANCE50`**:
  - Giảm ngay **50,000 đ** trực tiếp trên hóa đơn.
  - Điều kiện: Đơn hàng thiết bị gia dụng (Category 6: Nồi cơm, chảo, bình đun) đạt từ **500,000 đ**.

- **Mã `CLEAN20`**:
  - Giảm ngay **20,000 đ** trực tiếp trên hóa đơn.
  - Điều kiện: Mua combo hóa phẩm tẩy rửa (Category 7: Nước giặt, nước rửa chén) từ **200,000 đ**.

- **Mã `FRESH20`**:
  - Giảm ngay **20,000 đ** trực tiếp trên hóa đơn.
  - Điều kiện: Đơn hàng thịt, trứng, hải sản tươi (Category 9) đạt từ **100,000 đ**.

---

## 3. QUY TẮC BÁN KÈM COMBO BÁCH HÓA (CROSS-SELL BUNDLE DISCOUNTS)
- **Combo Thiết Bị Bếp**: Mua nồi cơm điện $\ge 1.8\text{L}$ $\rightarrow$ Giảm **20%** cho chảo chống dính Sunhouse hoặc tặng muỗng xới cơm cao cấp.
- **Combo Giặt Xả Tiết Kiệm**: Mua can nước giặt 3.6kg $\rightarrow$ Giảm **15%** khi mua kèm can nước xả vải Downy/Comfort.
- **Combo Nhu Yếu Phẩm**: Mua lốc 10 cuộn giấy vệ sinh $\rightarrow$ Giảm **10,000 đ** khi mua kèm combo 3 cuộn túi rác sinh học.
- **Combo Thịt Tươi**: Mua 500g thịt ba rọi MeatDeli $\rightarrow$ Giảm 5,000 đ khi mua kèm vỉ 10 quả trứng gà Ba Huân.
