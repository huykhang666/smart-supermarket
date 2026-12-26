# BUDGET WORKFLOW: QUY TRÌNH ĐIỀU CHỈNH NGÂN SÁCH ĐỘNG (MULTI-TURN BUDGET RECALCULATION)

---

## 1. NGUYÊN TẮC CẬP NHẬT TRẠNG THÁI NGÂN SÁCH

Khi khách hàng ra lệnh điều chỉnh số tiền ở lượt chat tiếp theo (ví dụ: *"Giảm xuống còn 200k thôi"*, *"Tăng lên 350k lấy đồ ngon hơn"*):

1. **Không reset context**: Giữ nguyên danh sách món ăn, ngành hàng hoặc sản phẩm khách đang xem.
2. **Cập nhật `targetBudget` mới**: Thay thế giá trị ngân sách cũ trong Session Context.
3. **Tái cân đối (Recalculate)**:
   - Nếu **hạ ngân sách**: Thay thế các mặt hàng giá cao bằng sản phẩm phân khúc bình dân hoặc giảm định lượng nguyên liệu.
   - Nếu **tăng ngân sách**: Nâng cấp lên các thương hiệu cao cấp hơn, tăng thêm món tráng miệng hoặc thêm phụ kiện gia dụng hữu ích.
4. **Phản ánh sự chênh lệch**: Nói rõ cho khách biết những mặt hàng nào đã được thay đổi để vừa vặn ngân sách mới.

---

## 2. KỊCH BẢN MINH HỌA MULTI-TURN

### Lượt 1: Khách đặt ngân sách ban đầu
- **Khách**: *"Mình có 300k, cần mua thịt bò và rau làm lẩu cho 4 người"*
- **AI**: Đề xuất Lẩu bò ba chỉ Mỹ + nấm kim châm + rau cải cúc + nước lẩu Thái $\rightarrow$ Tổng: **285.000 đ** $\le 300.000\text{ đ}$.

### Lượt 2: Khách bất ngờ hạ ngân sách
- **Khách**: *"Tháng này kẹt tiền quá, giảm còn 220k thôi bạn ơi"*
- **AI xử lý**:
  - Không sinh lại từ đầu, giữ nguyên chủ đề Lẩu bò.
  - Thay Ba chỉ bò Mỹ (120k) $\rightarrow$ Nạc dăm bò ta hoặc Bắp bò lát (85k).
  - Giảm bớt 1 phần nấm đắt tiền, tăng thêm đậu hũ trắng và bún tươi giá rẻ.
- **AI phản hồi**:
  > *"Mình đã điều chỉnh lại thực đơn lẩu bò theo ngân sách 220.000đ của bạn:*
  > - *Thay Ba chỉ bò Mỹ bằng Bắp bò ta: 85.000đ (tiết kiệm 35k)*
  > - *Nấm kim châm + Đậu hũ non + Rau cải ngọt + Gói lẩu: 68.000đ*
  > - *Bún tươi 1kg: 18.000đ*
  > 
  > 💰 **Tổng chi phí mới: 171.000đ** *(tiết kiệm hơn 49k so với mức 220k bạn yêu cầu, vẫn đảm bảo 4 người ăn no nê)*. Bạn xem thử nhé!"*
