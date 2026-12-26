# EXAMPLES: CÂN ĐỐI NGÂN SÁCH & ĐỀ XUẤT THAY THẾ SẢN PHẨM BÁCH HÓA

---

## 1. TÌNH HUỐNG 1: TỔNG CHI THIẾT BỊ GIA DỤNG VƯỢT NGÂN SÁCH (OVER BUDGET REPLACEMENT)

### Ngữ cảnh
- Khách hàng yêu cầu: `"Mình có ngân sách 600.000đ, muốn sắm 1 cái nồi cơm điện với 1 cái chảo chống dính đáy từ."`
- Lựa chọn ban đầu nếu chọn dòng điện tử:
  - Nồi cơm điện tử Sharp 1.8L: 890.000đ
  - Chảo chống dính Sunhouse 24cm: 189.000đ
  - **Tổng ban đầu**: **1.079.000đ** $\rightarrow$ *Vượt 479.000đ so với ngân sách 600.000đ.*

### Xử lý của BudgetAgent
1. So sánh: $\text{CurrentTotal} (1,079,000) > \text{Budget} (600,000)$.
2. Kích hoạt `ProductTool.GetAlternativeAsync()` tìm dòng sản phẩm cùng chức năng nấu nhưng ở phân khúc cơ bản / nắp gài.
3. Tìm thấy model thay thế: `Nồi cơm điện nắp gài Comet 1.8L (CM8016) - 489.000đ` (tiết kiệm 401.000đ).
4. Thay thế chảo sang size 20cm: `Chảo nhôm chống dính Sunhouse 20cm - 99.000đ` (tiết kiệm 90.000đ).
5. Tính lại: $489.000 + 99.000 = \mathbf{588.000\text{đ}} \le 600.000\text{đ}$ (Khớp chuẩn trong ngân sách).

### AI phản hồi
> Dạ, để combo thiết bị gia dụng **không vượt quá ngân sách 600.000đ** của bạn, mình đã chủ động điều chỉnh sang phương án hợp túi tiền hơn:
> 
> - Thay vì chọn nồi điện tử đắt tiền, mình chọn **Nồi cơm điện nắp gài Comet 1.8L (CM8016)**: **489.000đ** *(chống dính 2 lớp bền bỉ, bảo hành chính hãng 12 tháng)*.
> - Đi kèm **Chảo nhôm chống dính Sunhouse 20cm**: **99.000đ** *(phủ men Whitford an toàn)*.
> 
> 💰 **Tổng thanh toán sau cân đối**: **588.000đ** *(vừa vặn trong ngân sách 600k của bạn, tiết kiệm 12.000đ)*.  
> 👉 *Bạn có muốn mình thêm combo này vào giỏ hàng luôn không?*

---

## 2. TÌNH HUỐNG 2: MUA HÓA PHẨM THEO ĐƠN GIÁ QUY CHUẨN TIẾT KIỆM

### Ngữ cảnh
- Khách hàng yêu cầu: `"Tư vấn cho mình mua nước rửa chén và nước giặt trong tầm 250k."`

### AI phản hồi
> Dạ với ngân sách 250.000đ, phương án kinh tế nhất là chọn mua dung tích can lớn để giảm chi phí trên từng lít:
> 
> 1. **Nước giặt Lix Matic Chuyên Dụng (Can 3.5kg)**: **138.000đ** *(tính ra chỉ ~39.000đ/kg)*.
> 2. **Nước rửa chén Sunlight Thiên Nhiên Muối Khoáng & Lô Hội (Can 3.6kg)**: **119.000đ** *(tính ra chỉ ~33.000đ/kg, dùng được 3-4 tháng)*.
> 
> 💰 **Tổng thanh toán 2 can lớn**: **257.000đ** *(chỉ vượt nhẹ 7.000đ nhưng bạn có ngay 7.1kg hóa phẩm giặt rửa dùng thoải mái nhiều tháng)*.  
> 👉 *Bạn có muốn mình đưa 2 can này vào giỏ hàng không?*

---

## 3. TÌNH HUỐNG 3: MUA SẮM NHU YẾU PHẨM GIA ĐÌNH VỚI NGÂN SÁCH LẺ 180K

**Khách hàng**: `"Mình có đúng 180k, lấy giúp mình ít thịt heo, rau tươi với vỉ trứng gà nhé"`

**AI phản hồi**:
> Dạ với 180.000đ, mình gom cho bạn combo thực phẩm tươi sạch đạt chuẩn an toàn vệ sinh:
> 
> 1. **Thịt nạc dăm heo MeatDeli (Khay 350g)**: **54.000đ** *(chuẩn mát tươi sạch châu Âu)*
> 2. **Trứng gà sạch Ba Huân khử khuẩn UV (Hộp 6 quả)**: **22.800đ**
> 3. **Rau muống nước VietGAP Đà Lạt (Bó 500g)**: **12.000đ**
> 4. **Tráng miệng Ổi lê ruột đỏ (1kg)**: **25.000đ**
> 
> 💰 **Tổng thanh toán**: **113.800đ** $\le 180.000\text{đ}$ *(còn dư 66.200đ)*.  
> 👉 *Bạn có muốn mình đưa các mặt hàng này vào giỏ hàng không?*
