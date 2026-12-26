# SmartSuperMarket-AI-Docs (Enterprise Grade 10/10)

> **Hệ sinh thái Tài liệu Kỹ thuật Toàn diện cho Phân hệ Trí tuệ Nhân tạo (AI) - Smart SuperMarket**
> **Trợ lý Bách hóa & Siêu thị Đa ngành hàng Thông minh (Omni-category Supermarket AI Concierge)**

---

## 📌 MỤC LỤC TỔNG QUAN

Hệ thống tài liệu được tổ chức theo chuẩn kiến trúc Enterprise AI phân tầng 10 lớp, bao quát toàn diện năng lực của **Smart SuperMarket**: tập trung vào mọi mặt hàng có thật trong siêu thị — thiết bị gia dụng, hóa mỹ phẩm, đồ dùng sinh hoạt, đồ mẹ & bé, giấy vệ sinh, chăm sóc cá nhân cho đến thực phẩm tươi sống và nhu yếu phẩm.

```text
SmartSuperMarket-AI-Docs/
│
├── README.md                           # Trang chỉ mục & bản đồ điều hướng hệ thống
│
├── 00_AI_Vision.md                     # ⭐ Tầm nhìn Siêu thị Bách hóa Đa ngành hàng (Retail-First & Dynamic Budget)
├── 01_AI_Architecture.md               # ⭐ Kiến trúc 10 tầng (Client → Controller → Context → Orchestrator → LLM Gateway → Tool Dispatcher → Tools → Services → Repositories → SQL)
├── 02_Agent_Design.md                  # ⭐ Thiết kế ShoppingAgent, InventoryAgent, PromotionAgent, GroceryAgent, BudgetAgent, CartAgent
├── 03_Tool_Calling.md                  # ⭐ Cơ chế Tool Dispatcher (Logging, Retry, Timeout, Parallel, Metrics)
├── 04_Database_Mapping.md              # ⭐ Chuỗi ánh xạ 7 bước: Table → Entity → Repo → Service → DTO → Tool → Agent
├── 05_System_Prompt.md                 # ⭐ Hiến pháp AI & Quy tắc Phân loại Intent (Retail Goods vs Grocery Basket)
├── 06_Workflow.md                      # ⭐ Quy trình Mua sắm Bách hóa, Đổi trả & Rổ hàng tươi sống End-to-End
├── 07_API_Contract.md                  # ⭐ DTO + API Contracts chuẩn RESTful
├── 08_Coding_Guideline.md              # ⭐ Quy tắc code chuẩn Enterprise & Clean Architecture
├── 09_Roadmap.md                       # ⭐ Lộ trình mở rộng hệ thống
├── 10_Optimization_Guide.md            # ⭐ Cẩm nang Tối ưu hóa Hiệu năng & Cache Redis
├── 11_Production_Hardening_Runbook.md  # ⭐ Sổ tay Vận hành, Giám sát & Rollback Production
├── 12_AI_Behavior_Configuration_Spec.md# ⭐ Đặc tả Chuẩn hóa Hành vi & Intent Routing Chi tiết
│
├── diagrams/                           # Sơ đồ kiến trúc Mermaid (.mmd)
│   ├── architecture.mmd                # Sơ đồ khối kiến trúc phân tầng 10 lớp
│   ├── sequence_chat.mmd               # Sơ đồ tuần tự tương tác đa tác nhân
│   ├── sequence_retail_shopping.mmd    # Sơ đồ tuần tự tư vấn sản phẩm bách hóa (Gia dụng, Hóa phẩm...)
│   ├── sequence_recipe.mmd             # Sơ đồ tuần tự tư vấn rổ hàng thực phẩm
│   ├── sequence_cart.mmd               # Sơ đồ tuần tự nạp sản phẩm vào giỏ hàng
│   ├── class_agent.mmd                 # Sơ đồ lớp (Class Diagram) Orchestrator, BaseAgent, Tools
│   └── database_mapping.mmd            # Sơ đồ luồng ánh xạ CSDL vào Context
│
├── prompts/                            # Hệ thống System Prompts phân tầng chuyên sâu
│   ├── system/                         # Lớp hiến pháp & phong cách cốt lõi
│   │   ├── identity.md                 # Định danh Trợ lý Mua sắm Siêu thị Đa ngành hàng, xưng "mình" - "bạn"
│   │   ├── rules.md                    # Quy tắc bất biến (Không bịa giá, không tự tạo voucher, Retail-First routing)
│   │   └── style.md                    # Phong cách tư vấn theo phân khúc & căn lề trái
│   ├── shopping/                       # Lớp tác vụ mua sắm chuyên biệt
│   │   ├── shopping.md                 # Shopping Planner (Tư vấn thiết bị gia dụng, hóa phẩm, đồ dùng sinh hoạt)
│   │   ├── recipe.md                   # Grocery Consultant (Tư vấn chọn thực phẩm tươi sống, hạn date lô hàng)
│   │   ├── budget.md                   # Budget Balancer (Cân đối ngân sách động theo yêu cầu của khách)
│   │   └── promotion.md                # Promotion Advisor (Quét Flash Sale, combo, voucher)
│   └── fewshot/                        # Lớp học tăng cường qua ví dụ mẫu (Few-shot)
│       ├── shopping.md                 # Ví dụ mẫu mua nồi cơm 500k, dầu gội giá rẻ, nước rửa chén can to
│       ├── budget.md                   # Ví dụ mẫu hạ giá khi vượt ngân sách
│       └── recipe.md                   # Ví dụ mẫu tư vấn rau củ VietGAP, thịt nạc dăm MeatDeli tại quầy
│
├── examples/                           # Thư viện kịch bản đối thoại & Dữ liệu mẫu thực tế
│   ├── shopping/                       # Tình huống mua sắm sản phẩm siêu thị thực tế
│   │   ├── buy_appliance.md            # Mua thiết bị gia dụng: nồi cơm điện bền rẻ, chảo chống dính đáy từ
│   │   ├── buy_cleaning_household.md   # Mua hóa phẩm giặt xả: nước giặt, nước rửa chén can to tiết kiệm
│   │   ├── buy_personal_care.md        # Mua chăm sóc cá nhân: dầu gội sạch gàu, sữa tắm, kem đánh răng
│   │   ├── buy_family_essentials.md    # Mua nhu yếu phẩm gia đình: giấy vệ sinh dai mềm, túi rác, màng bọc PE
│   │   ├── buy_baby_care.md            # Mua đồ mẹ & bé: tã bỉm êm thoáng, khăn ướt sơ sinh 0% cồn
│   │   ├── buy_fresh_grocery.md        # Mua thực phẩm tươi sống: thịt heo sạch, trứng gà, rau củ VietGAP
│   │   └── buy_retail_goods.md         # Mua sắm tổng hợp các ngành hàng bán lẻ siêu thị
│   ├── inventory/                      # Tình huống quản trị kho & lô hàng
│   │   ├── out_of_stock.md             # Xử lý hết hàng & đề xuất sản phẩm thay thế
│   │   ├── near_expiry.md              # Báo cáo hàng cận date cho Quản lý
│   │   └── alternative.md              # Ma trận đề xuất thay thế tương thích
│   ├── budget/                         # Tính toán ngân sách động theo yêu cầu khách
│   │   ├── dynamic_budget_calculation.md # Tính toán ngân sách động theo bất kỳ số tiền nào (50k, 180k, 450k...)
│   │   └── budget_adjustment_flow.md   # Quy trình tăng/giảm ngân sách tức thì (multi-turn recalculation)
│   ├── edge_cases.md                   # Xử lý tình huống ngoại lệ & injection
│   └── api_examples.md                 # Bộ mẫu cURL & JSON Request/Response
│
├── templates/                          # Biểu mẫu chuẩn hóa mở rộng cho AI Coding Agent
│   ├── agent_template.md               # Mẫu khởi tạo Agent mới kế thừa BaseAgent
│   ├── tool_template.md                # Mẫu khai báo Tool
│   ├── service_template.md             # Mẫu khai báo Service nghiệp vụ & EF Core
│   └── workflow_template.md            # Mẫu thiết kế quy trình AI mới
│
├── knowledge/                          # Thư viện Tri thức & Quy tắc Nghiệp vụ Cốt lõi (Ground Truth)
│   ├── supermarket/
│   │   └── category_structure.md       # Bảng phân loại 10 ngành hàng siêu thị (Gia dụng, Hóa phẩm, Đồ cá nhân, Đồ tươi...)
│   ├── business_rules/
│   │   ├── voucher/
│   │   │   └── voucher_priority.md     # Thứ tự ưu tiên 5 tầng: Flash Sale → Combo → Voucher → Point → Member
│   │   ├── discount/
│   │   │   └── flash_sale_rules.md     # Khung giờ & tỷ lệ giảm giá Flash Sale
│   │   ├── inventory/
│   │   │   └── expiry_thresholds.md    # Ngưỡng an toàn kho & khóa bán khi hết hạn
│   │   └── faq/
│   │       └── customer_faq.md         # Giải đáp chính sách bảo hành thiết bị, an toàn thực phẩm & đổi trả
│   ├── discount_rules.md               # Bảng quy tắc giải cứu hàng tươi sống & xả hàng gia dụng
│   ├── promotion_rules.md              # Quy định áp dụng voucher
│   └── recipes/
│       └── vietnamese_recipes.md       # Quy chuẩn đóng gói & bảo quản thực phẩm tươi sống
│
└── workflow/                           # Thư mục Quy trình Nghiệp vụ Chuyên biệt (Modular Workflows)
    ├── retail_shopping.md              # Quy trình tư vấn sản phẩm bách hóa, so sánh phân khúc & độ bền
    ├── meal.md                         # Quy trình mua sắm rổ hàng thực phẩm & hàng tươi sống theo kho
    ├── cart.md                         # Quy trình 1-Click nạp sản phẩm vào giỏ hàng
    ├── checkout.md                     # Quy trình thanh toán & đối soát khuyến mãi
    ├── promotion.md                    # Quy trình tự động quét Flash Sale
    ├── refund.md                       # Quy trình hỗ trợ bảo hành & đổi trả sản phẩm
    └── inventory.md                    # Quy trình kiểm soát tồn kho & lập dự thảo PO
```
