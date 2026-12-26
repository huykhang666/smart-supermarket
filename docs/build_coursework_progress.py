from pathlib import Path
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.enums import TA_LEFT
from reportlab.lib import colors
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, PageBreak, Image
from xml.sax.saxutils import escape
from PIL import Image as PillowImage, ImageDraw, ImageFont
from docx.shared import Inches

root = Path(__file__).resolve().parents[1]
out = root / "output"
out.mkdir(exist_ok=True)
erd = out / "Coursework_ERD.png"
canvas = PillowImage.new("RGB", (1400, 590), "#ffffff")
draw = ImageDraw.Draw(canvas)
regular = ImageFont.truetype("C:/Windows/Fonts/arial.ttf", 24)
bold = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 27)
boxes = [
    ((35, 25, 575, 245), "Categories", ["Id (PK)", "Name"]),
    ((825, 25, 1365, 245), "Products", ["Id (PK), CategoryId (FK)", "Barcode, Name, Price", "Quantity, ExpiryDate"]),
    ((35, 345, 575, 565), "Sales", ["Id (PK)", "SoldAtUtc, Total"]),
    ((825, 345, 1365, 565), "SaleLines", ["Id (PK), SaleId (FK)", "ProductId (FK)", "Quantity, UnitPrice"]),
]
for rect, title, fields in boxes:
    x1, y1, x2, y2 = rect
    draw.rounded_rectangle(rect, radius=12, fill="#f3f6fa", outline="#244869", width=3)
    draw.rectangle((x1 + 2, y1 + 2, x2 - 2, y1 + 48), fill="#244869")
    draw.text((x1 + 14, y1 + 8), title, font=bold, fill="white")
    for i, field in enumerate(fields):
        draw.text((x1 + 16, y1 + 60 + i * 38), field, font=regular, fill="#142d4b")
for y in (135, 455):
    draw.line((575, y, 825, y), fill="#244869", width=4)
    draw.polygon([(825, y), (809, y - 9), (809, y + 9)], fill="#244869")
    draw.text((647, y - 34), "1 : N", font=regular, fill="#244869")
draw.line((1095, 245, 1095, 345), fill="#244869", width=4)
draw.polygon([(1095, 345), (1086, 329), (1104, 329)], fill="#244869")
draw.text((1110, 270), "1 : N", font=regular, fill="#244869")
canvas.save(erd)
pages = [
    [
        ("title", "Smart Supermarket — Báo cáo tiến độ"),
        ("body", "Ngày 26/12/2026 · Bản đối chiếu phục vụ đồ án Windows Forms C# và .NET."),
        ("head", "1. Phạm vi hiện tại"),
        ("body", "Giải pháp có WinForms, WPF và Backend hiện hữu. Một danh mục và luồng bán hàng dùng chung đã được bổ sung bằng EF Core và SQL Server LocalDB. PostgreSQL của Backend vẫn hoạt động theo cấu trúc trước đây."),
        ("body", "Hai giao diện đọc cùng dữ liệu khi mở Danh mục SQL Server. Các màn hình POS, nhập hàng, kiểm kho và báo cáo cũ vẫn dùng Backend PostgreSQL. Chưa chuyển toàn bộ nghiệp vụ sang SQL Server."),
        ("head", "2. Kiến trúc"),
        ("body", "WinForms / WPF → Coursework.Data → CatalogService → CatalogDbContext → SQL Server LocalDB."),
        ("body", "Các bảng gồm Categories, Products, Sales và SaleLines. Mỗi sản phẩm thuộc một danh mục. Một hóa đơn có nhiều dòng bán. Dòng bán lưu đơn giá tại thời điểm giao dịch."),
        ("body", "Khi bán, dịch vụ kiểm tra số lượng, trừ tồn kho và lưu hóa đơn trong cùng một giao dịch. Báo cáo doanh thu truy vấn theo khoảng ngày."),
        ("head", "3. Kết quả kiểm tra"),
        ("body", "Bản Release của solution đã biên dịch thành công. Kiểm thử SQL Server thực hiện thêm, sửa sản phẩm, bán hàng, kiểm tra tồn kho và đối chiếu doanh thu. Kiểm tra trực tiếp giao diện và máy khác vẫn cần thực hiện."),
    ],
    [
        ("title", "Đối chiếu 10 công việc"),
        ("item", "1. WinForms và WPF — Hai dự án build được. WinForms có mục Danh mục SQL Server; WPF mở cùng danh mục từ trang sản phẩm."),
        ("item", "2. SQL Server và EF Core — Có DbContext, quan hệ khóa ngoại, migrations, truy vấn và lưu bất đồng bộ cho danh mục, hóa đơn. Các nghiệp vụ cũ chưa chuyển hết."),
        ("item", "3. Phân tầng — Giao diện gọi CatalogService; dịch vụ dùng CatalogDbContext. Cấu trúc này áp dụng cho mô-đun mới."),
        ("item", "4. Chạy luồng — Kiểm thử dịch vụ trên LocalDB đạt. Chưa kiểm thử thao tác giao diện trực tiếp ở cả hai ứng dụng."),
        ("item", "5. Nhập liệu — WinForms có ErrorProvider, hộp thoại nhập liệu, chọn danh mục, tìm kiếm có trì hoãn và phím Ctrl+F."),
        ("item", "6. Báo cáo — Có lọc doanh thu theo ngày, xuất Excel/PDF và xem trước khi in danh mục. Đã viết luồng nhập CSV có kiểm tra và giao dịch."),
        ("item", "7. Biểu đồ — WinForms vẽ số lượng theo danh mục bằng GDI+ từ dữ liệu truy vấn."),
        ("item", "8. Bất đồng bộ — Truy vấn và lưu dùng async; nhập CSV có thanh tiến trình, xuất tệp chạy nền."),
        ("item", "9. Publish — Đã xuất bản Windows x64 self-contained cho WinForms và WPF. Cần thử trên máy khác có SQL Server phù hợp."),
        ("item", "10. Hồ sơ — Có báo cáo tiến độ, hướng dẫn chạy và sơ đồ dữ liệu. Phân công theo tên thành viên và video demo còn cần bổ sung."),
        ("body", "Lưu ý: bản hiện tại là mốc triển khai. Cần hoàn tất chuyển các nghiệp vụ cốt lõi và kiểm thử trực tiếp trước khi coi là đủ toàn bộ rubric."),
    ],
    [
        ("title", "Hướng dẫn chạy và nghiệm thu"),
        ("head", "1. Chạy từ mã nguồn"),
        ("body", "Cài .NET SDK 10 và SQL Server LocalDB. Tại thư mục solution, chạy dotnet run --project Desktop hoặc dotnet run --project Desktop.Wpf. Mở Danh mục SQL Server trong WinForms, hoặc vào trang sản phẩm và chọn Danh mục SQL Server trong WPF."),
        ("body", "Khi mở danh mục lần đầu, ứng dụng chạy migrations và tạo dữ liệu mẫu nếu danh mục còn trống. Mặc định dùng database SmartSupermarketCourse trên LocalDB. Có thể đặt SMART_SUPERMARKET_COURSE_DB để chọn chuỗi kết nối SQL Server khác."),
        ("body", "Các màn hình cũ cần Backend và PostgreSQL. Chạy dotnet run --project Backend ở một terminal riêng khi sử dụng các màn hình đó."),
        ("head", "2. Kiểm tra và xuất bản"),
        ("body", "Chạy dotnet run --project Coursework.SmokeTests để kiểm tra danh mục, bán hàng, tồn kho, báo cáo và nhập dữ liệu. Kết quả kiểm thử đã đạt trên máy phát triển."),
        ("body", "Bản Windows x64 nằm trong output/publish/WinForms và output/publish/WPF. Bản self-contained vẫn cần kết nối SQL Server cho mô-đun danh mục."),
        ("head", "3. Phân công và việc còn lại"),
        ("body", "Nhóm cần điền tên người phụ trách cho giao diện, nghiệp vụ dữ liệu, báo cáo và kiểm thử. Chưa có thông tin thành viên để ghi tên chính xác."),
        ("body", "Tiếp theo, kiểm tra giao diện trên Windows, hoàn thiện chuyển POS và nhập kho sang nguồn dữ liệu thống nhất, thử bản publish trên máy khác, bổ sung video demo và biên bản nghiệm thu."),
    ]
]
doc = Document()
section = doc.sections[0]
section.page_width, section.page_height = Cm(21), Cm(29.7)
section.top_margin = section.bottom_margin = Cm(2)
section.left_margin = section.right_margin = Cm(2.2)
normal = doc.styles["Normal"]
normal.font.name = "Times New Roman"
normal.font.size = Pt(11)
normal.paragraph_format.space_after = Pt(6)
for style in ("Title", "Heading 1"):
    doc.styles[style].font.name = "Times New Roman"
    doc.styles[style].font.color.rgb = RGBColor(20, 45, 75)
for n, page in enumerate(pages):
    if n: doc.add_page_break()
    for kind, text in page:
        if kind == "title": doc.add_heading(text, 0)
        elif kind == "head": doc.add_heading(text, 1)
        else: doc.add_paragraph(text)
    if n == 0: doc.add_picture(str(erd), width=Cm(15))
doc.save(out / "BaoCao_TienDo_Coursework.docx")

pdfmetrics.registerFont(TTFont("TimesVN", "C:/Windows/Fonts/times.ttf"))
pdfmetrics.registerFont(TTFont("TimesVNB", "C:/Windows/Fonts/timesbd.ttf"))
styles = {
    "title": ParagraphStyle("TitleVN", fontName="TimesVNB", fontSize=19, leading=24, spaceAfter=14, textColor=colors.HexColor("#142d4b")),
    "head": ParagraphStyle("HeadVN", fontName="TimesVNB", fontSize=14, leading=18, spaceBefore=8, spaceAfter=6, textColor=colors.HexColor("#142d4b")),
    "body": ParagraphStyle("BodyVN", fontName="TimesVN", fontSize=11.5, leading=15, spaceAfter=8, alignment=TA_LEFT),
    "item": ParagraphStyle("ItemVN", fontName="TimesVN", fontSize=11.5, leading=15, spaceAfter=9),
}
story = []
for n, page in enumerate(pages):
    if n: story.append(PageBreak())
    for kind, text in page:
        story.append(Paragraph(escape(text), styles[kind]))
    if n == 0:
        story.extend([Spacer(1, 8), Image(str(erd), width=420, height=177)])
def footer(canvas, doc):
    canvas.setFont("TimesVN", 9)
    canvas.drawRightString(A4[0] - 50, 28, str(doc.page))
SimpleDocTemplate(str(out / "BaoCao_TienDo_Coursework.pdf"), pagesize=A4,
                  leftMargin=55, rightMargin=55, topMargin=48, bottomMargin=48).build(story, onFirstPage=footer, onLaterPages=footer)
