using System.Drawing.Drawing2D;

namespace Thaghr;

/// <summary>شعار «ثغر»: نجمة ثمانية ذهبية يخترقها باب حصن مقوّس (design/logo-options/C-fortress-gate.svg).
/// مصدر واحد للرسم: الأيقونة وصورة المثبّت وصفحة «حول» كلها من هنا.</summary>
public static class Logo
{
    static readonly Color Bg = Color.FromArgb(0x14, 0x18, 0x1A), Gold = Color.FromArgb(0xC9, 0xA9, 0x61), Olive = Color.FromArgb(0x7E, 0x9A, 0x6E);

    /// <summary>يرسم الشعار في مربع؛ small = نسخة مبسّطة لمقاسات ١٦–٢٤ (بلا قنديل ولا عتبة)</summary>
    public static void Draw(Graphics g, RectangleF r, bool small = false, bool background = true)
    {
        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 256f, r.Height / 256f);

        using var bg = new SolidBrush(Bg);
        using var gold = new SolidBrush(Gold);
        if (background)
            using (var p = Theme.RoundRect(new Rectangle(0, 0, 256, 256), small ? 40 : 56)) g.FillPath(bg, p);

        // في المقاسات الصغيرة النجمة أكبر لتملأ الأيقونة
        float h = small ? 86 : 74;
        g.FillRectangle(gold, 128 - h, 128 - h, 2 * h, 2 * h);
        var s = g.Save();
        g.TranslateTransform(128, 128);
        g.RotateTransform(45);
        g.FillRectangle(gold, -h, -h, 2 * h, 2 * h);
        g.Restore(s);

        using var gate = new GraphicsPath();
        float w = small ? 34 : 28, top = small ? 66 : 74, bottom = small ? 206 : 196;
        gate.AddLine(128 - w, bottom, 128 - w, 124);
        gate.AddBezier(128 - w, 124, 128 - w, 104, 112, 90, 128, top);
        gate.AddBezier(128, top, 144, 90, 128 + w, 104, 128 + w, 124);
        gate.AddLine(128 + w, 124, 128 + w, bottom);
        gate.CloseFigure();
        g.FillPath(bg, gate);

        if (!small)
        {
            using var olive = new SolidBrush(Olive);
            using (var t = Theme.RoundRect(new Rectangle(92, 190, 72, 8), 3)) g.FillPath(olive, t);
            g.FillEllipse(gold, 119, 125, 18, 18);
        }
        g.Restore(state);
    }

    public static Bitmap Render(int size, bool? small = null)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        Draw(g, new RectangleF(0, 0, size, size), small ?? size <= 24);
        return bmp;
    }

#if DEBUG
    /// <summary>أداة تطوير: Thaghr.exe --make-icon &lt;projectDir&gt; ← Assets/app.ico + Assets/logo.png + صور المثبّت</summary>
    public static void Export(string root)
    {
        int[] sizes = { 16, 24, 32, 48, 256 };
        var frames = sizes.Select(s => { using var b = Render(s); using var ms = new MemoryStream(); b.Save(ms, System.Drawing.Imaging.ImageFormat.Png); return ms.ToArray(); }).ToList();
        using (var fs = File.Create(Path.Combine(root, "Assets", "app.ico")))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                byte b = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
                w.Write(b); w.Write(b); w.Write((byte)0); w.Write((byte)0);
                w.Write((ushort)1); w.Write((ushort)32);
                w.Write(frames[i].Length); w.Write(offset);
                offset += frames[i].Length;
            }
            foreach (var f in frames) w.Write(f);
        }
        using (var b = Render(512)) b.Save(Path.Combine(root, "Assets", "logo.png"));
        // صورة المثبّت الصغيرة (BMP بخلفية بيضاء كما يرسمها Inno Setup)، بمقاسين للشاشات العادية وعالية الدقة
        foreach (var px in new[] { 58, 116 })
        {
            using var b = new Bitmap(px, px);
            using (var g = Graphics.FromImage(b)) { g.Clear(Color.White); Draw(g, new RectangleF(2, 2, px - 4, px - 4)); }
            b.Save(Path.Combine(root, "installer", $"wizard-small-{px}.bmp"), System.Drawing.Imaging.ImageFormat.Bmp);
        }
    }
#endif
}
