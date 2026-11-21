using System.Drawing.Printing;

namespace Thaghr;

/// <summary>
/// طباعة قصة أو فصل (ومنها الحفظ PDF عبر «Microsoft Print to PDF» في نافذة الطباعة).
/// نص أسود على ورق أبيض، من اليمين لليسار، مع تقسيم الفقرة الطويلة على صفحتين عند الحاجة.
/// </summary>
public static class StoryPrinter
{
    public enum Style { Para, Chapter, Sub, Verse, Quote, Sources }
    public record Block(string Text, Style Style);

    /// <summary>pdfPath للتحقق أثناء التطوير فقط: يطبع مباشرة إلى ملف PDF بلا نافذة</summary>
    public static void Print(IWin32Window owner, string title, string subtitle, IReadOnlyList<Block> blocks, string pdfPath = null)
    {
        if (blocks.Count == 0) return;
        using var doc = new PrintDocument { DocumentName = "ثغر — " + title };
        if (pdfPath == null)
        {
            using var dlg = new PrintDialog { Document = doc, UseEXDialog = true, AllowSomePages = false };
            if (dlg.ShowDialog(owner) != DialogResult.OK) return;
        }
        else
        {
            doc.PrinterSettings = new PrinterSettings { PrinterName = "Microsoft Print to PDF", PrintToFile = true, PrintFileName = pdfPath };
            doc.PrintController = new StandardPrintController();
        }

        using var titleFont = Theme.ReadingFont(18f, FontStyle.Bold);
        using var subFont = Theme.Font(10f);
        using var chapterFont = Theme.ReadingFont(14f, FontStyle.Bold);
        using var subHeadFont = Theme.ReadingFont(12.5f, FontStyle.Bold);
        using var bodyFont = Theme.ReadingFont(12f);
        using var verseFont = Theme.QuranFont(12.5f);
        using var smallFont = Theme.Font(8.5f);
        using var fmt = new StringFormat(StringFormatFlags.DirectionRightToLeft | StringFormatFlags.LineLimit) { Trimming = StringTrimming.Word };   // LineLimit: أسطر كاملة فقط عند تقسيم الفقرة
        using var center = new StringFormat(StringFormatFlags.DirectionRightToLeft) { Alignment = StringAlignment.Center };

        Font FontOf(Style s) => s switch
        {
            Style.Chapter => chapterFont, Style.Sub => subHeadFont, Style.Verse => verseFont,
            Style.Sources => smallFont, _ => bodyFont,
        };

        int index = 0, page = 0;
        string pending = null;   // بقية فقرة لم تتسع لها الصفحة السابقة
        doc.PrintPage += (_, e) =>
        {
            var g = e.Graphics;
            var area = e.MarginBounds;
            float y = area.Top;
            page++;
            if (page == 1)
            {
                g.DrawString(title, titleFont, Brushes.Black, new RectangleF(area.Left, y, area.Width, 60), fmt);
                y += g.MeasureString(title, titleFont, area.Width, fmt).Height + 4;
                if (!string.IsNullOrEmpty(subtitle))
                {
                    g.DrawString(subtitle, subFont, Brushes.DimGray, new RectangleF(area.Left, y, area.Width, 40), fmt);
                    y += g.MeasureString(subtitle, subFont, area.Width, fmt).Height + 10;
                }
            }
            while (index < blocks.Count)
            {
                var b = blocks[index];
                var font = FontOf(b.Style);
                bool boxed = b.Style is Style.Verse or Style.Quote;
                float inset = boxed ? 18 : 0;
                string text = pending ?? b.Text;
                if (b.Style == Style.Chapter && pending == null) y += 10;
                var avail = new SizeF(area.Width - 2 * inset, area.Bottom - y);
                if (avail.Height < font.GetHeight(g) * 2) break;   // لا مكان لسطرين: صفحة جديدة
                var need = g.MeasureString(text, font, avail, fmt, out int chars, out int _);
                if (chars <= 0) break;
                string part = chars < text.Length ? text[..chars] : text;
                var rect = new RectangleF(area.Left + inset, y, avail.Width, need.Height);
                if (boxed)
                    using (var pen = new Pen(Color.Gray, 1))
                        g.DrawLine(pen, area.Right - 4, y, area.Right - 4, y + need.Height);   // خط جانبي للآيات والأحاديث
                g.DrawString(part, font, b.Style is Style.Sources ? Brushes.DimGray : Brushes.Black, rect, fmt);
                y += need.Height + (b.Style == Style.Chapter ? 6 : 10);
                if (chars < text.Length) { pending = text[chars..].TrimStart(); break; }
                pending = null;
                index++;
            }
            g.DrawString("ثغر · صفحة " + ArabicText.Num(page), smallFont, Brushes.Gray,
                new RectangleF(area.Left, area.Bottom + 10, area.Width, 20), center);
            e.HasMorePages = index < blocks.Count;
        };
        try { doc.Print(); }
        catch (Exception ex)
        {
            Log.Error("Print", ex);
            MessageBox.Show(owner, "تعذّرت الطباعة. تأكد من الطابعة المختارة ثم حاول مرة أخرى.", "ثغر",
                MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }
    }
}
