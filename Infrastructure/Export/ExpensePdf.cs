using System.Globalization;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Infrastructure.Export;

public static class ExpensePdf
{
    public const string ContentType = "application/pdf";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static ExpensePdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        // The chiseled image has no system fonts, so we register our own
        var asm = typeof(ExpensePdf).Assembly;
        foreach (var name in asm.GetManifestResourceNames()
                     .Where(n => n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = asm.GetManifestResourceStream(name)!;
            FontManager.RegisterFont(stream);
        }
    }

    public static byte[] Build(IReadOnlyList<ExportRow> rows, string currency, DateOnly from, DateOnly to)
    {
        var total = rows.Sum(x => x.Amount);

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Noto Sans"));

            page.Header().PaddingBottom(8)
                .Text($"Expenses {from:dd.MM.yyyy} – {to:dd.MM.yyyy}, {currency}")
                .FontSize(14).Bold();

            page.Content().Table(t =>
            {
                t.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(58);  // date
                    c.RelativeColumn(2);   // shop
                    c.RelativeColumn(2);   // category / subcategory
                    c.RelativeColumn(3);   // description
                    c.ConstantColumn(64);  // amount
                });

                t.Header(h =>
                {
                    h.Cell().Element(HeadCell).Text("Date").Bold();
                    h.Cell().Element(HeadCell).Text("Shop").Bold();
                    h.Cell().Element(HeadCell).Text("Category").Bold();
                    h.Cell().Element(HeadCell).Text("Description").Bold();
                    h.Cell().Element(HeadCell).AlignRight().Text("Amount").Bold();
                });

                foreach (var x in rows)
                {
                    t.Cell().Element(Cell).Text($"{x.Date:dd.MM.yyyy}");
                    t.Cell().Element(Cell).Text(x.Shop);
                    t.Cell().Element(Cell).Text(x.SubCategory is null ? x.Category : $"{x.Category} / {x.SubCategory}");
                    t.Cell().Element(Cell).Text(x.Description ?? "");
                    t.Cell().Element(Cell).AlignRight().Text(x.Amount.ToString("N2", Inv));
                }

                t.Cell().ColumnSpan(4).PaddingTop(6).AlignRight().Text("Total").Bold();
                t.Cell().PaddingTop(6).AlignRight().Text(total.ToString("N2", Inv)).Bold();
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.CurrentPageNumber();
                x.Span(" / ");
                x.TotalPages();
            });
        })).GeneratePdf();

        static IContainer Cell(IContainer c) =>
            c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3);

        static IContainer HeadCell(IContainer c) =>
            c.BorderBottom(1).PaddingVertical(4);
    }
}