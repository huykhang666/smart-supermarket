# WORKFLOW: QUY TRÌNH HỖ TRỢ ĐỔI TRẢ & BẢO HÀNH (REFUND & WARRANTY WORKFLOW)

```mermaid
flowchart TD
    Customer([Khách hàng yêu cầu hỗ trợ đổi trả / bảo hành]) --> Agent[CustomerSupportAgent]
    Agent --> CheckCategory{Loại sản phẩm?}
    
    %% Nhánh 1: Thiết bị gia dụng & Đồ dùng nhà bếp
    CheckCategory -- Thiết bị gia dụng / Đồ điện tử --> CheckApplianceTime{Thời gian mua hàng?}
    CheckApplianceTime -- <= 7 ngày --> DefectCheck{Lỗi từ nhà sản xuất?}
    DefectCheck -- Có lỗi kỹ thuật --> ReplaceNew[1 đổi 1 sản phẩm mới ngay lập tức]
    DefectCheck -- Lỗi do sử dụng --> GuideUse[Hướng dẫn sử dụng & bảo quản]
    CheckApplianceTime -- > 7 ngày & <= 24 tháng --> WarrantyCenter[Kích hoạt bảo hành chính hãng theo tem/phiếu]
    CheckApplianceTime -- Hết hạn bảo hành --> OutOfWarranty[Hỗ trợ sửa chữa tính phí ưu đãi]
    
    %% Nhánh 2: Hóa mỹ phẩm & Đồ dùng gia đình
    CheckCategory -- Hóa phẩm / Đồ dùng sinh hoạt --> CheckPackTime{<= 48 giờ từ khi nhận hàng?}
    CheckPackTime -- Có & Rách/Rò rỉ/Lỗi bao bì --> ReplacePack[Đổi mới ngay sản phẩm nguyên vẹn]
    CheckPackTime -- Không --> RejectPack[Từ chối do đã mở nắp / quá hạn]
    
    %% Nhánh 3: Thực phẩm tươi sống
    CheckCategory -- Thực phẩm tươi sống --> CheckFreshTime{<= 24 giờ từ khi nhận hàng?}
    CheckFreshTime -- Có & Hư hỏng/Dập nát --> UploadImg[Yêu cầu ảnh chụp hóa đơn & tem lô date]
    UploadImg --> RefundAction[1-Click hoàn tiền hoặc giao bù hàng tươi mới]
    CheckFreshTime -- Quá 24 giờ --> RejectFresh[Từ chối theo chính sách bảo quản lạnh]
```

---

## 1. PHẠM VI CHÍNH SÁCH ĐỔI TRẢ & BẢO HÀNH

### 1. Thiết bị gia dụng & Đồ dùng nhà bếp (Nồi cơm, ấm siêu tốc, bếp, chảo...)
- **1 đổi 1 trong 7 ngày**: Áp dụng khi máy không hoạt động, lỗi mâm nhiệt, hở viền, lỗi nguồn điện từ nhà sản xuất.
- **Bảo hành chính hãng 12 - 24 tháng**: Hỗ trợ gửi sản phẩm về trung tâm bảo hành của hãng (Sunhouse, Comet, Sharp, Philips...).

### 2. Hóa mỹ phẩm & Đồ dùng sinh hoạt gia đình (Nước giặt, nước rửa chén, dầu gội, giấy...)
- Hỗ trợ đổi trả trong **48 giờ** nếu bao bì bị rách vỡ, rò rỉ dung dịch hoặc giao nhầm mã hàng.

### 3. Thực phẩm tươi sống & Đông lạnh (Thịt, cá, rau củ quả)
- Hỗ trợ đổi trả trong **24 giờ** đầu kể từ khi nhận hàng nếu phát hiện sản phẩm dập nát, ôi thiu, không đạt cam kết chất lượng.
