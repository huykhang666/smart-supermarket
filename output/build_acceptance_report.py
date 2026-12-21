from pathlib import Path
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'output'
OUT.mkdir(exist_ok=True)
DOCX = OUT / 'SmartSupermarket_BaoCaoNghiemThu.docx'
PDF = OUT / 'SmartSupermarket_BaoCaoNghiemThu.pdf'
FIG = OUT / 'SoDoThanhPhan.png'

canvas = Image.new('RGB', (1500, 430), '#F6F9FB')
draw = ImageDraw.Draw(canvas)
font_file = 'C:/Windows/Fonts/arial.ttf'; bold_file = 'C:/Windows/Fonts/arialbd.ttf'
font = ImageFont.truetype(font_file, 26) if Path(font_file).exists() else ImageFont.load_default()
bold = ImageFont.truetype(bold_file, 29) if Path(bold_file).exists() else font
boxes = [(35,100,430,300,'WinForms Desktop\n.NET 10 Windows'),(550,100,950,300,'Backend API\n.NET 10 + PostgreSQL'),(1070,100,1465,300,'Frontend Web\nReact / TypeScript')]
for x1,y1,x2,y2,label in boxes:
    draw.rounded_rectangle((x1,y1,x2,y2), radius=24, fill='#E3F0F2', outline='#145A70', width=4)
    lines=label.split('\n')
    draw.text(((x1+x2)//2, y1+66), lines[0], font=bold, fill='#143A57', anchor='mm')
    draw.text(((x1+x2)//2, y1+125), lines[1], font=font, fill='#253746', anchor='mm')
draw.line((430,200,550,200), fill='#00776F', width=6); draw.polygon([(550,200),(530,188),(530,212)],fill='#00776F')
draw.line((950,200,1070,200), fill='#00776F', width=6); draw.polygon([(1070,200),(1050,188),(1050,212)],fill='#00776F')
draw.text((750,365),'API runtime: PostgreSQL  |  PaymentService Desktop: SQL Server riêng',font=font,fill='#40545E',anchor='mm')
canvas.save(FIG)

sections = [
 ('1. Tóm tắt kết quả', [
  'Báo cáo tổng hợp bằng chứng có trong mã nguồn và các lần kiểm tra đã ghi nhận. Bộ kiểm thử tự động gần nhất đạt 309/309; bản WinForms framework-dependent đã publish thành công. Nhóm chưa xác minh kết nối PostgreSQL/SQL Server thật, chưa chạy ứng dụng trên máy thứ hai và chưa lưu ảnh chụp giao diện runtime. Vì vậy chưa kết luận đạt toàn bộ tiêu chí nghiệm thu.',
  'Phạm vi kiểm tra là repository ở commit 9802fd4 (main). Mẫu trình bày trong bản này do nhóm tự xây dựng cho đồ án; cần đối chiếu với biểu mẫu chính thức của trường nếu có. Bảng phân công dựa trên nội dung nhóm đã cung cấp.'
 ]),
 ('2. Mục lục', [
  '1. Tóm tắt kết quả', '2. Mục lục', '3. Phạm vi và phương pháp', '4. Phân công nhóm', '5. Kiến trúc và cơ sở dữ liệu', '6. Kết quả theo 9 tiêu chí', '7. Hướng dẫn chạy', '8. Kết luận và việc còn lại', 'Phụ lục A. Bằng chứng trong repository', 'Phụ lục B. Danh sách ảnh cần bổ sung'
 ]),
 ('3. Phạm vi và phương pháp', [
  'Đã đối chiếu mã nguồn Desktop WinForms, Backend, EF Core migrations, cấu hình chạy, checklist bàn giao và kết quả test được ghi trong docs/RELEASE_AND_DATABASE_CHECKLIST.md. Không có biên bản chạy thử tại cửa hàng hoặc môi trường máy thứ hai.',
  '“Có bằng chứng” nghĩa là có thể kiểm tra trong repository hoặc log test được ghi rõ. Nội dung thiết kế, tên tính năng và checklist chưa tự chứng minh thao tác runtime. Trạng thái “Một phần” không phải kết luận rubric đạt.'
 ]),
 ('4. Phân công nhóm', [
  'Bảng phân công dưới đây chép lại nhiệm vụ theo nội dung nhóm cung cấp; chưa đối chiếu được với hai PDF phân công nội bộ vì chúng không có trong workspace.'
 ]),
 ('5. Kiến trúc và cơ sở dữ liệu', [
  'Repository hiện có Desktop WinForms (.NET 10 Windows), Backend Web API (.NET 10), Frontend web và Tests. Backend cấu hình runtime dùng PostgreSQL; riêng Desktop PaymentService còn có kho thanh toán ADO.NET SQL Server độc lập. Do đó không mô tả SQL Server là cơ sở dữ liệu duy nhất.',
  'AppDbContext khai báo 31 DbSet. Migrations và Backend/Database/Schema.PostgreSQL.sql là artefact PostgreSQL. Script schema được sinh ra nhưng chưa áp dụng thành công lên PostgreSQL thật trong lần kiểm tra ghi nhận. docs/Database_Design_ERD.pdf có trong repo; cần kiểm tra lại ERD với mô hình hiện tại trước khi nộp vì tài liệu thiết kế cũ còn mô tả SQL Server/20 bảng.',
  'Các nhóm thực thể trong DbContext: tài khoản/khách hàng (User, Customer, PointHistory, Voucher); danh mục/sản phẩm/nhà cung cấp; kho/lô/kiểm kê; nhập hàng; đơn hàng/khuyến mãi/thanh toán; nhân viên/ca/chấm công; nhật ký. Quan hệ chi tiết xem ERD gốc trong docs/Database_Design_ERD.pdf.'
 ]),
 ('6. Kết quả theo 9 tiêu chí', [
  'Cách diễn giải tiêu chí dựa trên ghi chú phân công trong ảnh người dùng gửi. Cột trạng thái chỉ ghi nhận mức bằng chứng hiện có, không thay cho rubric chính thức của trường.'
 ]),
 ('7. Hướng dẫn chạy', [
  'Yêu cầu: Windows hỗ trợ .NET 10 Desktop Runtime cho bản framework-dependent; PostgreSQL cho Backend; cấu hình SQL Server riêng nếu dùng mô-đun PaymentService cũ.',
  '1) Cấu hình Backend/appsettings.json với ConnectionStrings:DefaultConnection trỏ PostgreSQL. 2) Tại thư mục gốc, chạy dotnet ef database update --project Backend/SmartSupermarket.Backend.csproj --startup-project Backend/SmartSupermarket.Backend.csproj. Có thể chạy API bằng dotnet run --project Backend/SmartSupermarket.Backend.csproj; Swagger ở /swagger. 3) Sao chép Desktop/appsettings.example.json thành appsettings.json cạnh executable và đặt Api:BaseUrl; đặt SMART_SUPERMARKET_SQL_CONNECTION nếu cần SQL Server payment. 4) Mở Desktop/Desktop.csproj trong Visual Studio hoặc chạy bản publish framework-dependent sau khi API sẵn sàng.',
  'Lệnh publish self-contained được mô tả trong docs/RELEASE_AND_DATABASE_CHECKLIST.md nhưng chưa hoàn tất do không tải được runtime pack từ NuGet. Bản framework-dependent đã publish; cần .NET 10 Desktop Runtime trên máy đích.'
 ]),
 ('8. Kết luận và việc còn lại', [
  'Bằng chứng hiện có xác nhận 309 test tự động đạt và framework-dependent WinForms publish thành công. Chưa có cơ sở xác nhận kết nối database thật, giao diện ở 100%/150% DPI, báo cáo Excel/PDF thực tế, self-contained publish hoặc triển khai máy thứ hai. Các tiêu chí phụ thuộc những hạng mục này giữ trạng thái chưa xác minh.',
  'Trước khi nộp, nhóm cần đối chiếu mẫu với yêu cầu chính thức của trường; bổ sung ảnh runtime WinForms; kết quả thao tác end-to-end với database; gói publish chạy trên máy thứ hai; xác nhận ERD khớp migration hiện tại.'
 ]),
 ('Phụ lục A. Bằng chứng trong repository', [
  'A1. docs/RELEASE_AND_DATABASE_CHECKLIST.md: lệnh test, kết quả 309 passed/0 failed, publish framework-dependent và các giới hạn đã ghi nhận.',
  'A2. Backend/Infrastructure/Persistence/AppDbContext.cs: 31 DbSet.',
  'A3. Backend/Database/Schema.PostgreSQL.sql và Backend/Migrations: schema/migration PostgreSQL; chưa phải bằng chứng database đã chạy.',
  'A4. Desktop/Services/DesktopConfiguration.cs, Desktop/appsettings.example.json và Desktop/Properties/PublishProfiles/WinX64-SelfContained.pubxml: cấu hình API và hồ sơ publish.',
  'A5. docs/Database_Design_ERD.pdf: sơ đồ ERD có sẵn; cần rà soát chênh lệch với schema hiện hành.'
 ]),
 ('Phụ lục B. Danh sách ảnh cần bổ sung', [
  'B1. Màn hình đăng nhập Admin và Staff; nhập sai thông tin và thông báo lỗi.',
  'B2. Sửa hồ sơ, đổi mật khẩu thành công/thất bại; lịch sử ca của hai Staff khác nhau.',
  'B3. Orders export có ProgressBar; Reports lọc cùng ngày, preview, Excel/PDF kết ca; biểu đồ trước/sau giao dịch.',
  'B4. CRUD, khóa ngoại, Include/Join và truy vấn async trên database; ảnh hoặc log thể hiện kết quả trước/sau.',
  'B5. Cùng các màn hình WinForms ở 100% và 150% DPI.',
  'B6. Ứng dụng chạy trên máy thứ hai và log khi mất kết nối API/database.'
 ])
]

assignments = [
 ('Kiên', 'WinForms và tài khoản', 'Tiêu chí 1–3', 'MainForm, EmployeeMainForm, điều hướng theo quyền; hồ sơ, đổi mật khẩu qua API; lịch sử riêng của Staff. Cần ảnh Admin/Staff, nhập sai, lưu hồ sơ, đổi mật khẩu và lịch sử hai tài khoản.'),
 ('Quân', 'Kiểm thử, biểu đồ và báo cáo', 'Tiêu chí 4, 5, 7', 'Mẫu nhập voucher, export đơn lớn có ProgressBar, lọc báo cáo cùng ngày, Excel/PDF kết ca, preview và biểu đồ trước/sau giao dịch. Cần file xuất và ảnh luồng nghiệp vụ thật.'),
 ('Khang', 'Backend và dữ liệu', 'Tiêu chí 6', 'API hồ sơ/đổi mật khẩu, tự cập nhật hồ sơ, quyền xem đơn; schema 31 DbSet, migration và PostgreSQL. Cần CRUD, khóa ngoại, Include/Join, truy vấn async và kết quả DB; rà CS8602, NU1902/NU1903 rồi chạy lại test.'),
 ('Đức Anh', 'Đóng gói và nghiệm thu', 'Tiêu chí 8–9', 'ZIP nguồn sạch, publish Desktop, cấu hình API/SQL, thử máy thứ hai và hướng dẫn chạy; điều phối demo Admin/Staff. Self-contained và máy thứ hai chưa xác minh.'),
 ('Triển', 'Báo cáo Word', 'Tiêu chí 9', 'Biên soạn báo cáo theo mẫu học thuật nhóm tự thiết kế, ánh xạ 9 tiêu chí với mục/hình/kết quả kiểm thử, ghi giới hạn và xuất DOCX/PDF. Cần đối chiếu với biểu mẫu chính thức của trường nếu có.')
]

criteria = [
 ('1', 'WinForms, điều hướng và quyền Admin/Staff', 'MainForm.cs, EmployeeMainForm.cs; cần xác nhận control/luồng bằng ảnh runtime.', 'Một phần'),
 ('2', 'Hồ sơ và đổi mật khẩu qua API', 'Auth API và AccountSettingsForm; chưa có ảnh thao tác thành công/thất bại.', 'Một phần'),
 ('3', 'Lịch sử ca riêng biệt cho Staff', 'API my-history và test tách dữ liệu hai Staff; chưa có ảnh WinForms đăng nhập hai tài khoản.', 'Một phần'),
 ('4', 'Export lớn và tiến độ', 'Checklist yêu cầu OrdersView/ProgressBar; chưa có file xuất/ảnh xác nhận runtime.', 'Chưa xác minh'),
 ('5', 'Báo cáo lọc ngày, preview và Excel/PDF', 'Checklist mô tả yêu cầu; chưa có artefact báo cáo thực tế trong output/pdf.', 'Chưa xác minh'),
 ('6', 'Backend, CRUD, quan hệ và dữ liệu', '31 DbSet, migration/schema, API; test DB thật không kết nối được. Chưa có minh chứng CRUD/query trên DB.', 'Một phần'),
 ('7', 'Biểu đồ và kết quả nghiệp vụ trước/sau', 'Chưa có ảnh biểu đồ hoặc số liệu bán hàng/nhập kho/phê duyệt thực tế.', 'Chưa xác minh'),
 ('8', 'Đóng gói, cấu hình và chạy máy thứ hai', 'Framework-dependent publish thành công; self-contained restore thất bại do NuGet TLS; chưa thử máy thứ hai.', 'Một phần'),
 ('9', 'Báo cáo nghiệm thu theo mẫu, có phụ lục', 'DOCX/PDF được tạo trong output; mẫu trường/bản duyệt Đức Anh và ảnh WinForms chưa có.', 'Một phần')
]

def shade(cell, fill):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement('w:shd'); shd.set(qn('w:fill'), fill); tcPr.append(shd)

def set_cell(cell, text, bold=False, color=None, size=8.5):
    cell.text = ''
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(2)
    run = p.add_run(text); run.bold = bold; run.font.name = 'Times New Roman'; run.font.size = Pt(size)
    if color: run.font.color.rgb = RGBColor(*color)
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER

doc = Document()
sec = doc.sections[0]
sec.top_margin = Inches(.65); sec.bottom_margin = Inches(.65); sec.left_margin = Inches(.75); sec.right_margin = Inches(.65)
normal = doc.styles['Normal']; normal.font.name='Times New Roman'; normal.font.size=Pt(11)
normal._element.rPr.rFonts.set(qn('w:eastAsia'),'Times New Roman')
normal.paragraph_format.line_spacing = 1.08; normal.paragraph_format.space_after=Pt(5)
for styname, size, color in [('Title',21,(20,58,87)),('Heading 1',15,(20,58,87)),('Heading 2',12,(0,119,111))]:
    st=doc.styles[styname]; st.font.name='Times New Roman'; st.font.size=Pt(size); st.font.bold=True; st.font.color.rgb=RGBColor(*color)
    st._element.rPr.rFonts.set(qn('w:eastAsia'),'Times New Roman')
header=sec.header.paragraphs[0]; header.alignment=WD_ALIGN_PARAGRAPH.RIGHT
r=header.add_run('SMART SUPERMARKET  |  BÁO CÁO NGHIỆM THU'); r.font.name='Times New Roman'; r.font.size=Pt(8); r.font.color.rgb=RGBColor(90,100,110)
footer=sec.footer.paragraphs[0]; footer.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=footer.add_run('Bản tổng hợp theo bằng chứng hiện có  •  Trang '); r.font.size=Pt(8)
fld=OxmlElement('w:fldSimple'); fld.set(qn('w:instr'),'PAGE'); footer._p.append(fld)

p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('TRƯỜNG: ........................................................'); r.bold=True; r.font.name='Times New Roman'; r.font.size=Pt(12); r.font.color.rgb=RGBColor(20,58,87)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('KHOA / BỘ MÔN: ..............................................'); r.font.name='Times New Roman'; r.font.size=Pt(11)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('BÁO CÁO ĐỒ ÁN / NGHIỆM THU'); r.bold=True; r.font.name='Times New Roman'; r.font.size=Pt(21); r.font.color.rgb=RGBColor(20,58,87)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('SMART SUPERMARKET'); r.bold=True; r.font.name='Times New Roman'; r.font.size=Pt(17); r.font.color.rgb=RGBColor(0,119,111)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('Môn học: ........................................................'); r.italic=True; r.font.size=Pt(11)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
p.add_run('Nhóm thực hiện: Kiên, Khang, Quân, Đức Anh, Triển').font.size=Pt(10)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
p.add_run('Giảng viên hướng dẫn: ........................................').font.size=Pt(10)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
p.add_run('Phạm vi mã nguồn: commit 9802fd4  |  Ngày lập: 20/12/2026').font.size=Pt(9)
p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('Mẫu trình bày tự thiết kế; cần đối chiếu biểu mẫu chính thức nếu trường yêu cầu.'); r.bold=True; r.font.color.rgb=RGBColor(160,65,0)
doc.add_page_break()

for title, paras in sections:
    doc.add_heading(title, level=1)
    if title == '4. Phân công nhóm':
        t=doc.add_table(rows=1, cols=4); t.alignment=WD_TABLE_ALIGNMENT.CENTER; t.style='Table Grid'
        for i,h in enumerate(['Người','Phụ trách','Tiêu chí','Nội dung và bằng chứng cần nộp']): set_cell(t.rows[0].cells[i],h,True,(255,255,255),8); shade(t.rows[0].cells[i],'145A70')
        for row in assignments:
            cells=t.add_row().cells
            for i,x in enumerate(row): set_cell(cells[i],x,size=8)
        for ptxt in paras: doc.add_paragraph(ptxt)
    elif title == '6. Kết quả theo 9 tiêu chí':
        for ptxt in paras: doc.add_paragraph(ptxt)
        t=doc.add_table(rows=1, cols=4); t.alignment=WD_TABLE_ALIGNMENT.CENTER; t.style='Table Grid'
        for i,h in enumerate(['Tiêu chí','Nội dung','Bằng chứng và giới hạn','Trạng thái']): set_cell(t.rows[0].cells[i],h,True,(255,255,255),8); shade(t.rows[0].cells[i],'145A70')
        for row in criteria:
            cells=t.add_row().cells
            for i,x in enumerate(row): set_cell(cells[i],x,size=8)
            shade(cells[3], 'E2F0D9' if row[3]=='Có bằng chứng' else ('FFF2CC' if row[3]=='Một phần' else 'FCE4D6'))
    elif title == '2. Mục lục':
        for ptxt in paras:
            p=doc.add_paragraph(ptxt)
            p.paragraph_format.left_indent=Inches(.15)
    else:
        for ptxt in paras:
            doc.add_paragraph(ptxt)
        if title == '5. Kiến trúc và cơ sở dữ liệu':
            p=doc.add_paragraph(); p.alignment=WD_ALIGN_PARAGRAPH.CENTER
            p.add_run().add_picture(str(FIG),width=Inches(6.6))
            p=doc.add_paragraph('Hình 1. Sơ đồ thành phần rút ra từ cấu hình và project hiện hành; không phải ảnh chụp runtime.')
            p.alignment=WD_ALIGN_PARAGRAPH.CENTER
            for run in p.runs: run.italic=True; run.font.size=Pt(8)

doc.save(DOCX)

# Deterministic PDF companion with the same section content, generated from the same data.
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import mm
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, KeepTogether
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
font_path = Path('C:/Windows/Fonts/arial.ttf')
bold_path = Path('C:/Windows/Fonts/arialbd.ttf')
if font_path.exists():
    pdfmetrics.registerFont(TTFont('ArialVN', str(font_path)))
    if bold_path.exists(): pdfmetrics.registerFont(TTFont('ArialVN-Bold', str(bold_path)))
    F='ArialVN'; FB='ArialVN-Bold' if bold_path.exists() else F
else: F='Helvetica'; FB='Helvetica-Bold'
styles=getSampleStyleSheet()
styles.add(ParagraphStyle(name='VNTitle',fontName=FB,fontSize=20,leading=25,textColor=colors.HexColor('#143A57'),alignment=TA_CENTER,spaceAfter=8))
styles.add(ParagraphStyle(name='VNSub',fontName=FB,fontSize=15,leading=19,textColor=colors.HexColor('#00776F'),alignment=TA_CENTER,spaceAfter=6))
styles.add(ParagraphStyle(name='VNHead',fontName=FB,fontSize=13,leading=17,textColor=colors.HexColor('#143A57'),spaceBefore=9,spaceAfter=5,keepWithNext=True))
styles.add(ParagraphStyle(name='VNBody',fontName=F,fontSize=9.5,leading=13,spaceAfter=5))
styles.add(ParagraphStyle(name='VNCell',fontName=F,fontSize=7.3,leading=9))
styles.add(ParagraphStyle(name='VNCellHead',fontName=FB,fontSize=7.3,leading=9,textColor=colors.white))
styles.add(ParagraphStyle(name='VNSmall',fontName=F,fontSize=8,leading=10,alignment=TA_CENTER))
story=[Spacer(1,30*mm),Paragraph('TRƯỜNG: ........................................................',styles['VNSmall']),Spacer(1,3*mm),Paragraph('KHOA / BỘ MÔN: ..............................................',styles['VNSmall']),Spacer(1,22*mm),Paragraph('BÁO CÁO ĐỒ ÁN / NGHIỆM THU',styles['VNTitle']),Paragraph('SMART SUPERMARKET',styles['VNSub']),Spacer(1,7*mm),Paragraph('Môn học: ........................................................',styles['VNSmall']),Spacer(1,5*mm),Paragraph('Nhóm thực hiện: Kiên, Khang, Quân, Đức Anh, Triển',styles['VNSmall']),Spacer(1,5*mm),Paragraph('Giảng viên hướng dẫn: ........................................',styles['VNSmall']),Spacer(1,8*mm),Paragraph('Phạm vi mã nguồn: commit 9802fd4  |  Ngày lập: 20/12/2026',styles['VNSmall']),Spacer(1,12*mm),Paragraph('<b>Mẫu trình bày tự thiết kế; cần đối chiếu biểu mẫu chính thức nếu trường yêu cầu.</b>',styles['VNBody']),PageBreak()]
for title, paras in sections:
    story.append(Paragraph(title,styles['VNHead']))
    if title=='4. Phân công nhóm':
        story.extend(Paragraph(x,styles['VNBody']) for x in paras)
        data=[[Paragraph(x,styles['VNCellHead']) for x in ['Người','Phụ trách','Tiêu chí','Nội dung và bằng chứng cần nộp']]]
        data += [[Paragraph(x,styles['VNCell']) for x in row] for row in assignments]
        t=Table(data,colWidths=[20*mm,34*mm,24*mm,105*mm],repeatRows=1,hAlign='LEFT')
        t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#145A70')),('GRID',(0,0),(-1,-1),.35,colors.HexColor('#B7C9D0')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),4),('RIGHTPADDING',(0,0),(-1,-1),4),('TOPPADDING',(0,0),(-1,-1),4),('BOTTOMPADDING',(0,0),(-1,-1),4)])); story.append(t)
    elif title=='6. Kết quả theo 9 tiêu chí':
        story.extend(Paragraph(x,styles['VNBody']) for x in paras)
        data=[[Paragraph(x,styles['VNCellHead']) for x in ['Tiêu chí','Nội dung','Bằng chứng và giới hạn','Trạng thái']]]
        data += [[Paragraph(x,styles['VNCell']) for x in row] for row in criteria]
        t=Table(data,colWidths=[18*mm,47*mm,91*mm,27*mm],repeatRows=1,hAlign='LEFT')
        cmds=[('BACKGROUND',(0,0),(-1,0),colors.HexColor('#145A70')),('GRID',(0,0),(-1,-1),.35,colors.HexColor('#B7C9D0')),('VALIGN',(0,0),(-1,-1),'TOP'),('LEFTPADDING',(0,0),(-1,-1),4),('RIGHTPADDING',(0,0),(-1,-1),4),('TOPPADDING',(0,0),(-1,-1),4),('BOTTOMPADDING',(0,0),(-1,-1),4)]
        for idx,row in enumerate(criteria,1): cmds.append(('BACKGROUND',(3,idx),(3,idx),colors.HexColor('#FFF2CC' if row[3]=='Một phần' else '#FCE4D6')))
        t.setStyle(TableStyle(cmds)); story.append(t)
    elif title=='2. Mục lục': story.extend(Paragraph(x,styles['VNBody']) for x in paras)
    else:
        story.extend(Paragraph(x,styles['VNBody']) for x in paras)
        if title=='5. Kiến trúc và cơ sở dữ liệu':
            from reportlab.platypus import Image as RLImage
            story.append(RLImage(str(FIG),width=170*mm,height=48.7*mm))
            story.append(Paragraph('Hình 1. Sơ đồ thành phần rút ra từ project hiện hành; không phải ảnh chụp runtime.',styles['VNSmall']))
def page(canvas, doc_):
    canvas.saveState(); canvas.setFont(F,7.5); canvas.setFillColor(colors.HexColor('#60757D'))
    canvas.drawString(18*mm,10*mm,'SMART SUPERMARKET  |  BÁO CÁO NGHIỆM THU')
    canvas.drawRightString(A4[0]-18*mm,10*mm,f'Trang {doc_.page}')
    canvas.restoreState()
SimpleDocTemplate(str(PDF),pagesize=A4,rightMargin=16*mm,leftMargin=16*mm,topMargin=17*mm,bottomMargin=17*mm,title='Báo cáo nghiệm thu Smart Supermarket',author='Nhóm Smart Supermarket').build(story,onFirstPage=page,onLaterPages=page)
print(str(DOCX).encode('ascii','backslashreplace').decode())
print(str(PDF).encode('ascii','backslashreplace').decode())
