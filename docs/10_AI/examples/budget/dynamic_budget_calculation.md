# BUDGET ARCHITECTURE: TÍNH TOÁN NGÂN SÁCH ĐỘNG THEO YÊU CẦU KHÁCH HÀNG (DYNAMIC BUDGET CONSTRAINTS)

---

## 1. NGUYÊN TẮC: KHÔNG CỐ ĐỊNH MỨC GIÁ

> [!IMPORTANT]
> **Hệ thống AI KHÔNG cố định 3 mức giá** (như 100k, 300k hay 500k).
> Ngân sách trong Smart SuperMarket hoàn toàn là **biến số động (Dynamic Variable)** do người dùng chỉ định trực tiếp trong câu chat:
> - Người dùng có thể yêu cầu bất kỳ con số nào: *35k, 70k, 120k, 180k, 250k, 420k, 650k, 1 triệu 2...*
> - AI có nhiệm vụ bóc tách số tiền (`targetBudget`), sau đó giải bài toán tối ưu ngân sách (Knapsack / Rebalancing) khớp với dữ liệu giá thật trong kho.

---

## 2. QUY TẮC XỬ LÝ THEO NGÂN SÁCH NGƯỜI DÙNG ĐƯA RA

### Trường hợp A: Khách hàng đưa ngân sách cụ thể (Explicit Budget)
Ví dụ: *"Mình có 180k..."*, *"Tìm nồi cơm dưới 450k..."*, *"Đi chợ 70k..."*
- **Ràng buộc cứng (Hard Constraint)**: $\text{Tổng tiền đề xuất} \le \text{Ngân sách khách yêu cầu}$.
- **Độ chính xác**: Phương án đề xuất phải đạt từ **$85\% - 100\%$** ngân sách khách đưa ra (tối ưu hóa giá trị, không thừa quá nhiều và không được vượt quá nếu không báo trước).
- **Nếu vượt nhẹ**: Bắt buộc gắn cờ `[Vượt ngân sách]` và nêu rõ lý do (ví dụ: cần thêm 15k để có thương hiệu uy tín hơn).

### Trường hợp B: Khách hàng KHÔNG đưa ngân sách (No Budget Specified)
Ví dụ: *"Nồi cơm nào dùng tốt?"*, *"Mua thực phẩm làm lẩu cho 4 người"*
- AI tự động đưa ra các phân khúc lựa chọn tương đối:
  - **Phân khúc Tiết kiệm (Budget Tier)**: Mức giá thấp nhất đáp ứng đủ nhu cầu.
  - **Phân khúc Hợp túi tiền nhất (Best Value - Khuyên dùng)**: Mức giá phổ thông cân bằng độ bền/chất lượng.
  - **Phân khúc Bền bỉ / Cao cấp (Durable / Premium Tier)**: Mức giá cao với tính năng và vật liệu vượt trội.

---

## 3. CÁC TÌNH HUỐNG THỰC TẾ (DYNAMIC CASE STUDIES)

### Case Study 1: Ngân sách lẻ bất kỳ — 180.000 đ cho 3 người ăn
- **Khách yêu cầu**: *"Mình có đúng 180k, đi chợ nấu bữa tối cho 3 người"*
- **Bóc tách**: `targetBudget = 180000`, `servings = 3`.
- **Cân đối thực tế**:
  - Thịt heo nạc dăm C.P (350g): 52,000 đ
  - Trứng vịt Ba Huân (3 quả): 11,500 đ
  - Canh cải thìa thịt băm (1 bó 400g + 100g thịt xay): 26,000 đ
  - Đậu hũ trắng chiên giòn (3 bìa): 9,000 đ
  - Cà chua, hành lá, ớt: 12,000 đ
  - Tráng miệng dưa hấu (1.5kg): 28,000 đ
- 💰 **Tổng chi phí**: **138,500 đ** $\le 180,000\text{ đ}$. Dư **41,500 đ** để mua thêm đồ uống hoặc gia vị.

---

### Case Study 2: Ngân sách thiết bị gia dụng — 450.000 đ
- **Khách yêu cầu**: *"Có cái chảo chống dính với nồi nấu canh nào tổng dưới 450k không?"*
- **Bóc tách**: `targetBudget = 450000`, `categories = [GiaDung]`.
- **Cân đối thực tế**:
  - Chảo chống dính Sunhouse đáy từ 24cm: 189,000 đ
  - Nồi Inox 3 đáy Fivestar 18cm: 219,000 đ
- 💰 **Tổng chi phí combo**: **408,000 đ** (Khớp 90.6% ngân sách 450k, tiết kiệm được 42k).

---

### Case Study 3: Ngân sách siêu tiết kiệm — 60.000 đ
- **Khách yêu cầu**: *"Hôm nay kẹt tiền còn có 60k, ăn được gì 2 bữa không?"*
- **Bóc tách**: `targetBudget = 60000`.
- **Cân đối thực tế**:
  - Trứng gà Ba Huân (hộp 6 quả): 22,800 đ
  - Rau muống nước (1 bó lớn 500g): 12,000 đ
  - 2 gói Mì Hảo Hảo tôm chua cay: 8,000 đ
  - 2 bìa đậu hũ trắng: 6,000 đ
- 💰 **Tổng chi phí**: **48,800 đ** $\le 60,000\text{ đ}$ (Đủ ăn no 2 bữa đạm thực vật + trứng + rau xanh).
