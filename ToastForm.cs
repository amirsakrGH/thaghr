using System.Drawing.Drawing2D;

namespace Thaghr;

/// <summary>إشعار هادئ منبثق في ركن الشاشة (نافذة خفيفة لا تسرق التركيز)</summary>
public class ToastForm : Form
{
    static ToastForm _current;

    readonly Item _item;
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    int _ticks;
    const int ShowTicks = 5 * 1000 / 30 + 20;   // مدة ظهور تقريباً ٥ ثوانٍ
    readonly Font _bodyFont = Theme.Font(13.5f, FontStyle.Bold);
    readonly Font _srcFont = Theme.Font(9f);
    readonly string _body;
    readonly string _src;

    const TextFormatFlags Flags = TextFormatFlags.Right | TextFormatFlags.RightToLeft |
                                  TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;

    readonly Action _onClick;

    /// <summary>onClick اختياري (مثل فتح أذكار الصباح)؛ بدونه النقر يغلق الإشعار فقط</summary>
    public static void ShowToast(Item item, Action onClick = null)
    {
        try { _current?.Close(); } catch { }
        _current = new ToastForm(item, onClick);
        _current.Show();
    }

    ToastForm(Item item, Action onClick)
    {
        _item = item;
        _onClick = onClick;
        _body = ArabicText.Display(item.Body);
        _src = ArabicText.Display(item.Source ?? "");
        Cursor = onClick != null ? Cursors.Hand : Cursors.Default;

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Card;
        DoubleBuffered = true;
        Opacity = 0;

        int textW = 330 - 44;
        int bh = TextRenderer.MeasureText(_body, _bodyFont, new Size(textW, 1000), Flags).Height;
        int sh = _src.Length > 0 ? TextRenderer.MeasureText(_src, _srcFont, new Size(textW, 1000), Flags).Height + 6 : 0;
        Size = new Size(330, Math.Min(260, 24 + bh + sh + 22));

        var wa = Screen.PrimaryScreen.WorkingArea;
        Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);
        Region = new Region(Theme.RoundRect(new Rectangle(0, 0, Width, Height), 14));

        Click += (_, _) => { Close(); _onClick?.Invoke(); };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x08000000 | 0x00000080;   // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            return cp;
        }
    }

    void Tick()
    {
        _ticks++;
        if (_ticks < 10) Opacity = Math.Min(0.96, _ticks / 10.0);                 // ظهور تدريجي
        else if (_ticks > ShowTicks) { Opacity -= 0.08; if (Opacity <= 0.05) Close(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var gold = new SolidBrush(Theme.Gold))
            g.FillRectangle(gold, Width - 5, 0, 5, Height);
        using (var pen = new Pen(Theme.Border))
        using (var path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 14))
            g.DrawPath(pen, path);

        int textW = Width - 44;
        var r = new Rectangle(14, 12, textW, Height - 24);
        TextRenderer.DrawText(g, _body, _bodyFont, r, Theme.Text, Flags);
        if (_src.Length > 0)
        {
            int bh = TextRenderer.MeasureText(_body, _bodyFont, new Size(textW, 1000), Flags).Height;
            TextRenderer.DrawText(g, _src, _srcFont, new Rectangle(14, 12 + bh + 6, textW, Height - bh - 24), Theme.SubText, Flags);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _timer.Dispose();
        _bodyFont.Dispose();
        _srcFont.Dispose();
        if (_current == this) _current = null;
        base.OnFormClosed(e);
    }
}
