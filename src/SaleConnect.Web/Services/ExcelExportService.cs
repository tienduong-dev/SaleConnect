using ClosedXML.Excel;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Web.Services;

/// <summary>Một cột trong file Excel: tiêu đề, cách lấy giá trị, định dạng số/ngày.</summary>
public record ExcelColumn<T>(string Header, Func<T, object?> Value, string? Format = null, double? Width = null);

/// <summary>Xuất danh sách ra file .xlsx bằng ClosedXML: dòng tiêu đề in đậm, cố định, có bộ lọc.</summary>
public class ExcelExportService
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public byte[] Build<T>(string sheetName, string title, IEnumerable<T> rows, IReadOnlyList<ExcelColumn<T>> columns)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(sheetName);

        // Dòng 1: tiêu đề file; dòng 2: thời điểm xuất; dòng 4: tiêu đề cột
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = $"Xuất lúc {DateTime.Now:HH:mm dd/MM/yyyy}";
        ws.Cell(2, 1).Style.Font.Italic = true;

        const int headerRow = 4;
        for (var c = 0; c < columns.Count; c++)
        {
            var cell = ws.Cell(headerRow, c + 1);
            cell.Value = columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#DBEAFE");
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
        }

        var r = headerRow + 1;
        foreach (var row in rows)
        {
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = ws.Cell(r, c + 1);
                SetValue(cell, columns[c].Value(row));
                if (columns[c].Format is string fmt) cell.Style.NumberFormat.Format = fmt;
            }
            r++;
        }

        var lastRow = Math.Max(headerRow, r - 1);
        ws.Range(headerRow, 1, lastRow, columns.Count).SetAutoFilter();
        ws.SheetView.FreezeRows(headerRow);
        ws.Columns(1, columns.Count).AdjustToContents();
        for (var c = 0; c < columns.Count; c++)
            if (columns[c].Width is double w) ws.Column(c + 1).Width = w;

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    private static void SetValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null: break;
            case string s: cell.Value = s; break;
            case decimal d: cell.Value = d; break;
            case int i: cell.Value = i; break;
            case double db: cell.Value = db; break;
            case bool b: cell.Value = b ? "Có" : "Không"; break;
            case DateTime dt: cell.Value = dt; break;
            case Enum e: cell.Value = e.GetDisplayName(); break;
            default: cell.Value = value.ToString() ?? ""; break;
        }
    }

    // ===== Các mẫu xuất dùng trong controller =====

    public byte[] Leads(IEnumerable<Lead> leads, IReadOnlyDictionary<string, string> userNames)
        => Build("Lead", "DANH SÁCH KHÁCH HÀNG TIỀM NĂNG", leads, new List<ExcelColumn<Lead>>
        {
            new("Họ tên", l => l.FullName),
            new("Công ty", l => l.CompanyName),
            new("Email", l => l.Email),
            new("Điện thoại", l => l.Phone),
            new("Nguồn", l => l.Source),
            new("Trạng thái", l => l.Status),
            new("Phụ trách", l => Name(userNames, l.AssignedToUserId)),
            new("Ngày tạo", l => l.CreatedAt, "dd/MM/yyyy"),
            new("Ghi chú", l => l.Notes, Width: 40)
        });

    public byte[] Customers(IEnumerable<Customer> customers, IReadOnlyDictionary<string, string> userNames)
        => Build("Khách hàng", "DANH SÁCH KHÁCH HÀNG", customers, new List<ExcelColumn<Customer>>
        {
            new("Tên khách hàng", c => c.Name),
            new("Loại", c => c.Type),
            new("Mã số thuế", c => c.TaxCode),
            new("Email", c => c.Email),
            new("Điện thoại", c => c.Phone),
            new("Địa chỉ", c => c.Address, Width: 40),
            new("Lĩnh vực", c => c.Industry),
            new("Người liên hệ chính", c => c.Contacts.FirstOrDefault(x => x.IsPrimary)?.FullName),
            new("Phụ trách", c => Name(userNames, c.OwnerUserId)),
            new("Khách hàng từ", c => c.CreatedAt, "dd/MM/yyyy")
        });

    public byte[] Deals(IEnumerable<Deal> deals, IReadOnlyDictionary<string, string> userNames)
        => Build("Cơ hội", "DANH SÁCH CƠ HỘI BÁN HÀNG", deals, new List<ExcelColumn<Deal>>
        {
            new("Tên cơ hội", d => d.Title, Width: 40),
            new("Khách hàng", d => d.Customer?.Name),
            new("Giai đoạn", d => d.Stage),
            new("Giá trị (VNĐ)", d => d.Value, "#,##0"),
            new("Dự kiến chốt", d => d.ExpectedCloseDate, "dd/MM/yyyy"),
            new("Ngày đóng", d => d.ClosedAt, "dd/MM/yyyy"),
            new("Lý do thất bại", d => d.LostReason),
            new("Phụ trách", d => Name(userNames, d.OwnerUserId)),
            new("Ngày tạo", d => d.CreatedAt, "dd/MM/yyyy")
        });

    private static string Name(IReadOnlyDictionary<string, string> names, string? id)
        => id != null && names.TryGetValue(id, out var n) ? n : "Chưa phân công";
}
