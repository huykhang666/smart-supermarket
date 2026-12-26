# WORKFLOW: QUY TRÌNH THANH TOÁN & ÁP MÃ ƯU ĐÃI (CHECKOUT WORKFLOW)

```mermaid
flowchart TD
    Cart[Khách xem Giỏ hàng Đa ngành hàng] --> CheckOut[Bấm Tiến hành Thanh toán]
    CheckOut --> PromoEngine[PromotionService tính toán 5 tầng ưu tiên]
    
    PromoEngine --> Step1[1. Trừ chiết khấu Flash Sale từng sản phẩm]
    Step1 --> Step2[2. Áp dụng giảm giá Combo mua kèm cross-sell]
    Step2 --> Step3[3. Kiểm tra & áp Voucher hợp lệ]
    Step3 --> Step4[4. Trừ điểm tích lũy thành viên nếu có]
    Step4 --> Step5[5. Ưu đãi thẻ thành viên VIP]
    
    Step5 --> TotalCalc[Tính toán Tổng thanh toán cuối cùng Final Total]
    TotalCalc --> PaymentGateway[Chuyển tiếp cổng thanh toán VietQR / ZaloPay / Tiền mặt]
```

---

## Các Bước Thực Thi Chi Tiết
1. **Đối soát giỏ hàng đa ngành hàng**: Kiểm tra tính sẵn sàng trong kho của các mặt hàng gia dụng, hóa mỹ phẩm, đồ cá nhân và thực phẩm.
2. **Áp dụng thứ tự ưu tiên 5 tầng (Voucher Priority)**: Đảm bảo không vi phạm quy tắc chống cộng dồn khuyến mãi sai quy định.
3. **Thanh toán linh hoạt**: Hỗ trợ thanh toán tiền mặt tại quầy POS, quét mã chuẩn VietQR tự động xác nhận hoặc cổng ZaloPay.
