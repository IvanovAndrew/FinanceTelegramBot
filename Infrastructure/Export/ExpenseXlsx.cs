using ClosedXML.Excel;
using Infrastructure.Export;

namespace TelegramBot.Export;

public static class ExpenseXlsx
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static byte[] Build(IReadOnlyList<ExportRow> rows, string currency)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Expenses");

        string[] headers = ["Date", "Shop", "Category", "Subcategory", "Description", $"Amount ({currency})"];
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
        ws.Row(1).Style.Font.Bold = true;

        var r = 2;
        foreach (var x in rows)
        {
            ws.Cell(r, 1).Value = x.Date.ToDateTime(TimeOnly.MinValue);
            ws.Cell(r, 1).Style.DateFormat.Format = "dd.mm.yyyy";
            ws.Cell(r, 2).Value = x.Shop;
            ws.Cell(r, 3).Value = x.Category;
            ws.Cell(r, 4).Value = x.SubCategory ?? "";
            ws.Cell(r, 5).Value = x.Description ?? "";
            ws.Cell(r, 6).Value = x.Amount;
            ws.Cell(r, 6).Style.NumberFormat.Format = "#,##0.00";
            r++;
        }

        var last = r - 1;
        ws.Cell(last + 2, 1).Value = "Total";
        ws.Cell(last + 2, 6).Value = rows.Sum(x => x.Amount);
        ws.Cell(last + 2, 6).Style.NumberFormat.Format = "#,##0.00";
        ws.Row(last + 2).Style.Font.Bold = true;

        ws.Range(1, 1, last, 6).SetAutoFilter();
        ws.SheetView.FreezeRows(1);

        // Set widths manually: AdjustToContents is unstable on Linux without system fonts
        double[] widths = [12, 24, 20, 20, 40, 16];
        for (var i = 0; i < widths.Length; i++) ws.Column(i + 1).Width = widths[i];

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}