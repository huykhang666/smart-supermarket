# EXAMPLES: CÁC ĐỐI THOẠI MUA SẮM SẢN PHẨM BÁCH HÓA & ĐỒ DÙNG SIÊU THỊ THỰC TẾ

---

## 1. TÌNH HUỐNG 1: TƯ VẤN THIẾT BỊ GIA DỤNG THEO NGÂN SÁCH

**Khách hàng**: `"Mình có tầm 700k, muốn sắm 1 cái nồi cơm điện nhỏ với 1 cái chảo chống dính xài bếp từ, siêu thị có loại nào ổn?"`

**Phân tích của ShoppingAgent**:
- Ngành hàng: Category 6 (Đồ dùng gia đình & Thiết bị nhà bếp).
- Ngân sách: `targetBudget = 700000`.
- Tiêu chí: Bền, dùng được bếp từ.
- Tool gọi: `ProductTool.SearchAsync(Category=6)`, `InventoryTool.GetStockAsync()`, `BudgetAgent.BalanceBudget()`.

**AI phản hồi**:
> Dạ chào bạn, với ngân sách 700.000đ cho cả nồi cơm và chảo chống dính, siêu thị có combo rất phù hợp:
> 
> 1. **Nồi cơm điện nắp gài Comet 1.8L (CM8016)**: **489.000đ** *(còn 8 chiếc)*  
>    *Đặc điểm*: Dung tích 1.8L thoải mái cho gia đình 3 - 4 người, lòng nồi phủ chống dính 2 lớp, mâm nhiệt lớn tỏa nhiệt đều, bảo hành chính hãng 12 tháng.
> 2. **Chảo chống dính đáy từ Sunhouse 24cm (SHG1124MCA)**: **189.000đ** *(còn 15 chiếc)*  
>    *Đặc điểm*: Đáy từ bắt từ cực nhạy, nhôm đúc nguyên khối phủ 3 lớp chống dính Whitford (Mỹ) 100% không PFOA.
> 
> 💰 **Tổng thanh toán combo**: $489.000\text{đ} + 189.000\text{đ} = \mathbf{678.000\text{đ}}$ *(nằm gọn trong ngân sách 700k của bạn, dư 22.000đ)*.  
> 👉 *Bạn có muốn mình thêm cả 2 sản phẩm này vào giỏ hàng luôn không?*

---

## 2. TÌNH HUỐNG 2: MULTI-TURN CONVERSATION — ĐỔI SẢN PHẨM SANG LOẠI TIẾT KIỆM HƠN

### Lượt 1: Khách hỏi mua nước giặt
**Khách hàng**: `"Tư vấn cho mình can nước giặt cửa trước nào thơm lâu."`

**AI phản hồi**:
> Dạ, với máy giặt cửa trước cần nước giặt ít bọt và lưu hương lâu, mình gợi ý bạn:
> - **Nước giặt OMO Matic Chuyên Gia Cửa Trước Hương Oải Hương (Can 3.6kg)**: **195.000đ** *(chuyên dụng cho máy giặt cửa trước, bảo vệ sợi vải và không để lại cặn)*.

### Lượt 2: Khách yêu cầu đổi sang loại rẻ hơn
**Khách hàng**: `"Có loại nào rẻ hơn không bạn ơi?"`

**Phân tích của ShoppingAgent**:
- Kế thừa Context: `Category = 7 (Hóa phẩm)`, `Item = Nước giặt máy cửa trước`.
- Kích hoạt `BudgetAgent` $\rightarrow$ tìm sản phẩm cùng nhóm có đơn giá thấp hơn.
- Tìm thấy: `Nước giặt Lix Matic Hương Nước Hoa (Can 3.5kg) - 138.000đ` (tiết kiệm 57.000đ).

**AI phản hồi**:
> Dạ được chứ! Bạn có thể chuyển sang **Nước giặt Lix Matic Hương Nước Hoa (Can 3.5kg)**:
> - **Giá bán**: **138.000đ** *(tiết kiệm được đúng **57.000đ** so với can OMO)*.
> - *Đặc điểm*: Công nghệ hòa tan nhanh, bọt vừa phải an toàn cho máy cửa trước, hương thơm nước hoa lưu lại trên vải cả ngày.
> 
> 👉 *Mình đã cập nhật sang **Can Lix 3.5kg (138.000đ)** vào danh sách cho bạn rồi nhé! Bạn có muốn mình nạp vào giỏ hàng không?*

---

## 3. TÌNH HUỐNG 3: MUA SẮM CHĂM SÓC CÁ NHÂN & ĐỒ DÙNG GIA ĐÌNH

**Khách hàng**: `"Lấy cho mình 1 chai dầu gội Clear bạc hà, 1 tuýp kem đánh răng Closeup với lốc giấy vệ sinh Pulppy nhé."`

**Phân tích của ShoppingAgent**:
- Sản phẩm 1: `Clear Bạc Hà 630g` — 142.000đ.
- Sản phẩm 2: `Closeup Tinh Thể Băng Tuyết 230g` — 39.000đ.
- Sản phẩm 3: `Lốc 10 cuộn giấy vệ sinh Pulppy 3 lớp` — 92.000đ.

**AI phản hồi**:
> Dạ, mình đã chọn đủ 3 sản phẩm theo đúng yêu cầu của bạn:
> 
> 1. **Dầu gội Clear Men Bạc Hà Mát Lạnh (Chai 630g)**: **142.000đ**
> 2. **Kem đánh răng Closeup Tinh Thể Băng Tuyết (Tuýp 230g)**: **39.000đ**
> 3. **Lốc 10 cuộn giấy vệ sinh Pulppy 3 lớp có lõi**: **92.000đ**
> 
> 💰 **Tổng thanh toán**: **273.000đ**.  
> 👉 *Bạn có muốn mình thêm ngay cả 3 mặt hàng này vào giỏ hàng không?*
