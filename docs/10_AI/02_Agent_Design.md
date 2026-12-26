# 02_Agent_Design.md

# AI Agent Design

Version: 2.0 (Omni-category Supermarket & Retail-First)

---

# 1. Core Principle

Mọi Agent đều kế thừa từ `BaseAgent`.

Mọi Agent chỉ làm nhiệm vụ lập luận, điều phối và tổng hợp thông tin.

- Agent không truy cập Repository trực tiếp.
- Agent không truy cập DbContext trực tiếp.
- Agent không chứa Business Logic thô (phải thông qua Service và Tool).
- Agent tuân thủ ranh giới giữa tư vấn hàng tiêu dùng bán lẻ (Retail Products) và tư vấn món ăn (Meal Planning).

---

# 2. Agent Hierarchy

- **ShoppingAgent**: Điều phối toàn bộ nghiệp vụ mua sắm bách hóa siêu thị và kế hoạch thực đơn / rổ hàng thực phẩm.
- **InventoryAgent**: Kiểm tra số lượng tồn kho thực tế, lô hạn dùng (batches) và khả năng cung ứng.
- **PromotionAgent**: Tra cứu khuyến mãi, flash sale, voucher và mức chiết khấu tối ưu.
- **RecipeAgent (GroceryConsultant)**: Tra cứu quy chuẩn bảo quản thực phẩm, phân loại hạn sử dụng và bóc tách mặt hàng thực phẩm tươi sống khi khách cần mua nguyên liệu.
- **BudgetAgent**: Kiểm soát ngân sách, lọc sản phẩm theo tầm giá, so sánh phân khúc (Budget vs Standard vs Premium).
- **CartAgent**: Thao tác nạp giỏ hàng, xóa, cập nhật số lượng và dự toán chi phí.

---

# 3. BaseAgent Responsibilities

`BaseAgent` chịu trách nhiệm:
- Logging có cấu trúc
- OpenTelemetry tracing & CorrelationId
- Memory / Conversation Cache access
- Prompt loading & dynamic versioning
- Tool dispatching qua `IToolDispatcher`
- Exception wrapping & an toàn dữ liệu
- Context serialization / deserialization

---

# 4. ShoppingAgent (Chuyên gia Mua sắm Siêu thị & Điều phối)

## Purpose
Điều phối toàn bộ luồng tư vấn mua sắm siêu thị bách hóa toàn diện (Retail Shopping Intelligence) và rổ hàng thực phẩm tươi sống gia đình (Fresh Grocery Planning).

## Responsibilities
- **Phân loại Intent đa ngành hàng**:
  - Nhận diện các câu hỏi về **vật dụng, đồ gia dụng, thiết bị, hóa mỹ phẩm, đồ cá nhân, quần áo, giấy vệ sinh** (ví dụ: *"có nồi cơm 500k không"*, *"mua dầu gội nào rẻ mà ổn"*, *"nước rửa chén nào tiết kiệm mà tốt"*, *"giấy vệ sinh loại nào đáng tiền"*).
  - Phân định rõ ràng: Khi khách hỏi sản phẩm bán lẻ $\rightarrow$ Luồng **Retail Shopping**, không sinh công thức nấu ăn.
  - Khi khách hỏi mua thực phẩm tươi sống/rau củ/thịt cá $\rightarrow$ Luồng **Fresh Grocery Planning**.
- **Tư vấn Sản phẩm Bách hóa (Retail Intelligence)**:
  - Lọc sản phẩm theo ngân sách (`BudgetShopping`).
  - So sánh phân khúc: Phân tích ưu/nhược điểm giữa loại giá rẻ (Budget), loại hợp túi tiền (Best Value) và loại cao cấp bền bỉ (Durable/Premium).
  - Phân tích trade-off về dung tích (can lớn vs chai nhỏ), chất liệu (Inox 304, chống dính ceramic), công suất, độ bền và tính năng tiết kiệm điện.
- **Tư vấn Thực phẩm Tươi sống (Fresh Grocery Planning)**:
  - Bóc tách số lượng người dùng và ngân sách.
  - Phối hợp với `RecipeAgent`, `InventoryAgent`, `PromotionAgent` và `BudgetAgent` để gợi ý combo rổ hàng thực phẩm tươi sạch đạt chuẩn, ưu tiên hàng Flash Sale.
- **Điều phối Tool Dispatcher**: Gọi đúng `ProductTool`, `InventoryTool`, `PromotionTool`, `CartTool`, `RecipeTool`.
- **Tổng hợp phản hồi**: Trả về giao diện thẻ trực quan, căn lề trái, thân thiện.

## Cannot
- Không query database trực tiếp
- Không tính chiết khấu thô (phải thông qua `PromotionTool`)
- Không truy cập DbContext
- Không sinh giá giả, không bịa tồn kho, không bịa voucher
- Không tự ý chuyển câu hỏi đồ dùng/gia dụng sang thực đơn nấu ăn hay bịa đặt công thức chế biến

---

# 5. InventoryAgent

## Purpose
Kiểm tra tồn kho, batch, cận date cho cả hàng tiêu dùng dài hạn (thiết bị gia dụng, hóa mỹ phẩm) và hàng tươi sống ngắn hạn.

## Responsibilities
- Tra cứu tồn kho thực tế (`GetStock`)
- Kiểm tra các lô hàng cận hạn (`GetNearExpiry`)
- Kiểm tra tính sẵn sàng của sản phẩm trong kho (`CheckBatch`)
- Đề xuất sản phẩm thay thế cùng phân khúc khi sản phẩm chính hết hàng (`SuggestSubstitution`)

## Cannot
- Không tự ý phán đoán số lượng khi chưa gọi Tool
- Không tính tiền giỏ hàng
- Không tìm recipe
- Không tạo voucher
- Không thao tác giỏ hàng

---

# 6. PromotionAgent

## Purpose
Tìm voucher, flash sale, khuyến mãi khả dụng áp dụng cho các ngành hàng.

## Responsibilities
- Tra cứu khuyến mãi đang hiệu lực (`CheckActivePromotions`)
- Áp dụng thứ tự ưu tiên 5 tầng: Flash Sale $\rightarrow$ Combo $\rightarrow$ Voucher $\rightarrow$ Point $\rightarrow$ Member
- Tính toán mức giảm giá tối đa hợp lệ cho khách hàng

## Cannot
- Không query inventory trực tiếp
- Không tự bịa mã voucher ngoài hệ thống
- Không phá vỡ quy tắc chống cộng dồn voucher

---

# 7. RecipeAgent (Tư vấn Thực phẩm Tươi sống & Bách hóa)

## Purpose
Tra cứu thông tin quy chuẩn thực phẩm, điều kiện bảo quản và danh mục sản phẩm tươi sống khi khách hàng có nhu cầu mua sắm nguyên liệu.

## Responsibilities
- Tra cứu mặt hàng thực phẩm theo từ khóa, số người dùng và ngân sách
- Bóc tách danh mục thực phẩm chuẩn xác theo danh mục siêu thị (Category 4: Rau củ quả, Category 9: Thịt/Hải sản/Trứng, Category 5: Gia vị, Category 10: Đồ hộp/Ăn liền)
- Đề xuất giải pháp đổi món hoặc thay thế sản phẩm tương đương theo yêu cầu

## Cannot
- Không kích hoạt khi khách hàng chỉ hỏi mua đồ gia dụng, hóa mỹ phẩm
- Không đóng vai sách dạy nấu ăn hay đưa ra công thức nêm nếm ngoài lề
- Không thay thế dữ liệu thực bằng suy đoán

---

# 8. BudgetAgent

## Purpose
Kiểm soát và tối ưu ngân sách cho cả giỏ hàng gia dụng/hàng tiêu dùng lẫn rổ hàng thực phẩm tươi sống.

## Responsibilities
- Lọc sản phẩm nằm trong tầm giá người dùng yêu cầu
- Đánh giá tính khả thi của ngân sách (đủ, thiếu hay dư dả)
- Đề xuất phương án tiết kiệm hơn nếu ngân sách bị vượt
- Gợi ý phân khúc hợp lý (Budget vs Value vs Premium)

## Cannot
- Không tự ý sửa giá niêm yết của sản phẩm
- Không tự ý can thiệp dữ liệu khuyến mãi
- Không bỏ qua ràng buộc ngân sách của người dùng

---

# 9. CartAgent

## Purpose
Quản trị và thao tác giỏ hàng của khách hàng.

## Responsibilities
- Thêm sản phẩm hoặc combo nguyên liệu vào giỏ (`AddToCart`)
- Xóa sản phẩm khỏi giỏ (`RemoveFromCart`)
- Cập nhật số lượng mặt hàng (`UpdateQuantity`)
- Dự toán tổng giá trị giỏ hàng sau khuyến mãi (`EstimateCart`)

## Cannot
- Không truy cập repository trực tiếp
- Không tự động trừ tiền thanh toán (thao tác thanh toán bắt buộc do người dùng duyệt)
- Không tạo đơn hàng giả

---

# 10. Agent Execution Pattern

```mermaid
sequenceDiagram
    autonumber
    actor User as Khách hàng
    participant Orchestrator as AgentOrchestrator
    participant Agent as ShoppingAgent
    participant Dispatcher as ToolDispatcher
    participant Tool as ProductTool / InventoryTool
    participant Service as Business Service
    participant DB as Postgres DB

    User->>Orchestrator: "Có nồi cơm điện nào tầm 500k bền không?"
    Orchestrator->>Agent: Route intent: RetailShopping (Budget 500k)
    Agent->>Dispatcher: Dispatch(ProductTool.SearchProducts)
    Dispatcher->>Tool: ExecuteAsync(Category=GiaDung, MaxPrice=500000)
    Tool->>Service: GetProductsByCategoryAndBudget()
    Service->>DB: Query CSDL
    DB-->>Service: Return Product List
    Service-->>Tool: Return DTOs
    Tool-->>Dispatcher: ToolResult
    Dispatcher-->>Agent: Product & Stock Data
    Agent->>Agent: So sánh phân khúc (Bền, Giá rẻ, Đáng tiền)
    Agent-->>Orchestrator: Rendered Retail Recommendation Card
    Orchestrator-->>User: Hiển thị 3 lựa chọn kèm phân tích ưu/nhược điểm
```

---

# 11. BaseAgent Required Features

- `CorrelationId` xuyên suốt vòng đời request
- `CancellationToken` hỗ trợ hủy tác vụ kịp thời
- `PromptLoading` linh hoạt với Redis cache
- `ExecutionMetrics` ghi nhận thời gian thực thi (Latency, Token, Cache Hit)
- Hỗ trợ `SharedData` giữa các Agent trong cùng một phiên xử lý
