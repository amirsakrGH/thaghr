using System.Drawing.Drawing2D;

namespace Thaghr;

/// <summary>
/// عناصر الواجهة الموحّدة. قاعدة التحديد الواحدة لكل العناصر القابلة للاختيار:
/// زوايا ٨ بكسل، خلفية Selection (لون التمييز بشفافية منخفضة)، شريط تمييز ٣ بكسل على الحافة اليمنى،
/// ولا يتغير حجم العنصر أبداً. مؤشر التركيز (لوحة المفاتيح) يُرسم داخل حدود العنصر نفسه فلا يتداخل مع جيرانه.
/// </summary>
public static class Ui
{
    public const int Radius = 8;
    public static readonly int[] Space = { 4, 8, 12, 16, 24 };

    public const TextFormatFlags RtlCenter = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
        TextFormatFlags.RightToLeft | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
    public const TextFormatFlags RtlRight = TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
        TextFormatFlags.RightToLeft | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;

    /// <summary>التحديد الموحّد داخل r (r يجب أن يكون داخل حدود العنصر)</summary>
    public static void DrawSelection(Graphics g, Rectangle r, bool selected, bool hover)
    {
        if (!selected && !hover) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Theme.RoundRect(r, Radius))
        using (var br = new SolidBrush(selected ? Theme.Selection : Theme.CardHover)) g.FillPath(br, path);
        if (selected)
            using (var br = new SolidBrush(Theme.Accent)) g.FillRectangle(br, r.Right - 3, r.Y + 6, 3, r.Height - 12);
    }

    /// <summary>حلقة التركيز: داخل الحدود بمسافة ٢ بكسل (لا تخرج فوق العناصر المجاورة)</summary>
    public static void DrawFocus(Graphics g, Rectangle bounds, bool focused)
    {
        if (!focused) return;
        var r = Rectangle.Inflate(bounds, -2, -2);
        r.Width -= 1; r.Height -= 1;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Theme.Gold, 1.5f) { DashStyle = DashStyle.Dot };
        using var path = Theme.RoundRect(r, Radius);
        g.DrawPath(pen, path);
    }
}

/// <summary>أساس العناصر المرسومة: تركيز بلوحة المفاتيح، RTL، بلا وميض</summary>
public abstract class UiControl : Control
{
    protected bool Hover;

    protected UiControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        RightToLeft = RightToLeft.Yes;
        TabStop = true;
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        Font = Theme.Font(10.5f);
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Hover = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }
    protected bool ShowFocus => Focused && ShowFocusCues;
    protected override void Dispose(bool disposing) { if (disposing) Font?.Dispose(); base.Dispose(disposing); }
}

/// <summary>مفتاح تشغيل/إيقاف</summary>
public class Toggle : UiControl
{
    bool _on;
    public event Action<bool> Changed;

    public Toggle(bool on) { _on = on; Size = new Size(52, 30); AccessibleRole = AccessibleRole.CheckButton; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool On
    {
        get => _on;
        set { if (_on == value) return; _on = value; Invalidate(); Changed?.Invoke(value); }
    }

    protected override void OnClick(EventArgs e) { base.OnClick(e); if (Enabled) On = !On; }
    protected override bool IsInputKey(Keys k) => k == Keys.Space || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode is Keys.Space or Keys.Enter) { On = !On; e.Handled = true; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var track = new Rectangle(4, 5, Width - 9, Height - 11);
        // الإيقاف بلون رمادي واضح في الثيمات الفاتحة والداكنة (لا لون الحدود الباهت)
        Color fill = _on && Enabled ? Theme.Accent : Palette.Mix(Theme.Border, Theme.SubText, Enabled ? 0.55 : 0.2);
        using (var path = Theme.RoundRect(track, track.Height / 2)) using (var br = new SolidBrush(fill)) g.FillPath(br, path);
        int d = track.Height - 6;
        // في الواجهة العربية «تشغيل» = المقبض يساراً (اتجاه التقدم من اليمين لليسار)
        int x = _on ? track.X + 3 : track.Right - d - 3;
        using (var br = new SolidBrush(_on ? Theme.OnAccent : Theme.Card)) g.FillEllipse(br, x, track.Y + 3, d, d);
        Ui.DrawFocus(g, ClientRectangle, ShowFocus);
    }
}

/// <summary>أزرار مقسّمة لاختيار واحد من عدة خيارات (الأسهم تنقل الاختيار)</summary>
public class Segments : UiControl
{
    readonly string[] _items;
    int _sel, _hover = -1;
    Rectangle[] _rects = Array.Empty<Rectangle>();
    public event Action<int> Changed;

    public Segments(string[] items, int selected)
    {
        _items = items;
        _sel = Math.Clamp(selected, 0, items.Length - 1);
        Height = Font.Height + 18;
        Width = items.Sum(s => TextRenderer.MeasureText(s, Font).Width + 26) + 8;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Selected
    {
        get => _sel;
        set { value = Math.Clamp(value, 0, _items.Length - 1); if (value == _sel) return; _sel = value; Invalidate(); Changed?.Invoke(value); }
    }

    void Layout2()
    {
        _rects = new Rectangle[_items.Length];
        int x = Width - 4;   // أول خيار في اليمين
        int total = _items.Sum(s => TextRenderer.MeasureText(s, Font).Width + 26);
        double k = (Width - 8) / (double)Math.Max(1, total);
        for (int i = 0; i < _items.Length; i++)
        {
            int w = (int)((TextRenderer.MeasureText(_items[i], Font).Width + 26) * k);
            _rects[i] = new Rectangle(x - w, 4, w, Height - 8);
            x -= w;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = Array.FindIndex(_rects, r => r.Contains(e.Location));
        if (h != _hover) { _hover = h; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = -1; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = Array.FindIndex(_rects, r => r.Contains(e.Location));
        if (h >= 0) Selected = h;
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // RTL: السهم الأيسر = الخيار التالي
        if (e.KeyCode == Keys.Left) Selected = _sel + 1;
        if (e.KeyCode == Keys.Right) Selected = _sel - 1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Layout2();
        using (var path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), Ui.Radius))
        {
            using var br = new SolidBrush(Theme.Bg);
            g.FillPath(br, path);
            using var pen = new Pen(Theme.Border);
            g.DrawPath(pen, path);
        }
        for (int i = 0; i < _items.Length; i++)
        {
            Ui.DrawSelection(g, _rects[i], i == _sel, i == _hover && Enabled);
            TextRenderer.DrawText(g, _items[i], Font, _rects[i], Enabled ? Theme.Text : Theme.SubText, Ui.RtlCenter);
        }
        Ui.DrawFocus(g, ClientRectangle, ShowFocus);
    }
}

/// <summary>منزلق بقيمة ظاهرة؛ الأسهم و Home/End من لوحة المفاتيح</summary>
public class Slider : UiControl
{
    readonly int _min, _max, _step;
    int _value;
    bool _drag;
    readonly Func<int, string> _format;
    public event Action<int> Changed;
    /// <summary>عند ترك الفأرة أو بعد مفتاح (لتطبيق الأشياء الثقيلة مرة واحدة)</summary>
    public event Action<int> Committed;

    public Slider(int min, int max, int step, int value, Func<int, string> format)
    {
        _min = min; _max = max; _step = step; _format = format;
        _value = Math.Clamp(value, min, max);
        Size = new Size(260, Math.Max(36, Font.Height + 12));
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            value = Math.Clamp((int)Math.Round((value - _min) / (double)_step) * _step + _min, _min, _max);
            if (value == _value) return;
            _value = value; Invalidate(); Changed?.Invoke(value);
        }
    }

    const int LabelW = 64;
    Rectangle Track => new(12, Height / 2 - 3, Width - LabelW - 24, 6);

    int ValueAt(int x)
    {
        var t = Track;
        double f = 1 - Math.Clamp((x - t.X) / (double)t.Width, 0, 1);   // RTL: الأقل في اليمين
        return (int)(_min + f * (_max - _min));
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _drag = true; Value = ValueAt(e.X); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_drag) Value = ValueAt(e.X); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (_drag) { _drag = false; Committed?.Invoke(_value); } }

    protected override bool IsInputKey(Keys k) => k is Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int before = _value;
        if (e.KeyCode == Keys.Left) Value = _value + _step;
        else if (e.KeyCode == Keys.Right) Value = _value - _step;
        else if (e.KeyCode == Keys.Home) Value = _min;
        else if (e.KeyCode == Keys.End) Value = _max;
        if (_value != before) Committed?.Invoke(_value);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var t = Track;
        double f = (_value - _min) / (double)(_max - _min);
        using (var path = Theme.RoundRect(t, 3)) using (var br = new SolidBrush(Theme.Border)) g.FillPath(br, path);
        int fx = (int)(t.Right - f * t.Width);
        var filled = new Rectangle(fx, t.Y, t.Right - fx, t.Height);
        if (filled.Width > 2) using (var path = Theme.RoundRect(filled, 3)) using (var br = new SolidBrush(Theme.Accent)) g.FillPath(br, path);
        using (var br = new SolidBrush(Theme.Accent)) g.FillEllipse(br, fx - 9, Height / 2 - 9, 18, 18);
        using (var br = new SolidBrush(Theme.Card)) g.FillEllipse(br, fx - 4, Height / 2 - 4, 8, 8);
        TextRenderer.DrawText(g, _format(_value), Font, new Rectangle(Width - LabelW, 0, LabelW - 4, Height), Theme.Text, Ui.RtlCenter);
        Ui.DrawFocus(g, ClientRectangle, ShowFocus);
    }
}

/// <summary>قائمة منسدلة بألوان الثيم، والعنصر المحدد بنفس أسلوب التحديد الموحّد</summary>
public class ThemedCombo : ComboBox
{
    public ThemedCombo()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Card;
        ForeColor = Theme.Text;
        Font = Theme.Font(10.5f);
        ItemHeight = Font.Height + 10;
        Width = 240;
        IntegralHeight = false;
        MaxDropDownItems = 12;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var g = e.Graphics;
        using (var br = new SolidBrush(Theme.Card)) g.FillRectangle(br, e.Bounds);
        bool sel = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
        Ui.DrawSelection(g, Rectangle.Inflate(e.Bounds, -2, -1), sel, false);
        var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height);
        TextRenderer.DrawText(g, GetItemText(Items[e.Index]), Font, r, Theme.Text, Ui.RtlRight);
    }
}

/// <summary>زر مرسوم: primary = بلون التمييز</summary>
public class UiButton : UiControl
{
    readonly bool _primary;
    public UiButton(string text, bool primary = false)
    {
        Text = text;
        _primary = primary;
        Font = Theme.Font(10.5f, FontStyle.Bold);
        Size = new Size(TextRenderer.MeasureText(text, Font).Width + 36, Font.Height + 16);
        AccessibleRole = AccessibleRole.PushButton;
    }

    protected override bool IsInputKey(Keys k) => k is Keys.Space or Keys.Enter || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color bg = _primary ? (Hover ? Palette.Mix(Theme.Accent, Theme.Text, 0.12) : Theme.Accent) : Hover ? Theme.CardHover : Theme.Bg;
        using (var path = Theme.RoundRect(r, Ui.Radius))
        {
            using var br = new SolidBrush(bg);
            g.FillPath(br, path);
            if (!_primary) { using var pen = new Pen(Theme.Border); g.DrawPath(pen, path); }
        }
        TextRenderer.DrawText(g, Text, Font, r, !Enabled ? Theme.SubText : _primary ? Theme.OnAccent : Theme.Text, Ui.RtlCenter);
        Ui.DrawFocus(g, ClientRectangle, ShowFocus);
    }
}

/// <summary>عنصر في قائمة التنقل (يمين الإعدادات وشريط النافذة الرئيسية)</summary>
public class NavItem : UiControl
{
    bool _selected;
    public NavItem(string text) { Text = text; Font = Theme.Font(11f, FontStyle.Bold); Height = 44; AccessibleRole = AccessibleRole.PageTab; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }

    protected override bool IsInputKey(Keys k) => k is Keys.Space or Keys.Enter || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var r = new Rectangle(4, 2, Width - 9, Height - 5);
        Ui.DrawSelection(g, r, _selected, Hover);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(r.X + 8, r.Y, r.Width - 26, r.Height), _selected ? Theme.Text : Theme.SubText, Ui.RtlRight);
        Ui.DrawFocus(g, ClientRectangle, ShowFocus);
    }
}

/// <summary>بطاقة معاينة ثيم: ذكر قصير بألوان الثيم نفسه</summary>
public class ThemeCard : UiControl
{
    public readonly Palette P;
    bool _selected;
    readonly Font _title = Theme.Font(10.5f, FontStyle.Bold), _small = Theme.Font(9f);

    public ThemeCard(Palette p, bool selected)
    {
        P = p; _selected = selected;
        Size = new Size(150, 120);
        AccessibleName = "ثيم " + p.Name;
        AccessibleRole = AccessibleRole.RadioButton;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }

    protected override bool IsInputKey(Keys k) => k is Keys.Space or Keys.Enter || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode is Keys.Space or Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var outer = new Rectangle(2, 2, Width - 5, Height - 5);
        using (var path = Theme.RoundRect(outer, 10))
        {
            using var br = new SolidBrush(P.Bg);
            g.FillPath(br, path);
            using var pen = new Pen(_selected ? Theme.Accent : Hover ? Theme.SubText : Theme.Border, _selected ? 3f : 1f);
            g.DrawPath(pen, path);
        }
        var card = new Rectangle(outer.X + 10, outer.Y + 10, outer.Width - 20, 58);
        using (var path = Theme.RoundRect(card, 6)) using (var br = new SolidBrush(P.Card)) g.FillPath(br, path);
        using (var br = new SolidBrush(P.Gold)) g.FillRectangle(br, card.Right - 3, card.Y + 8, 3, card.Height - 16);
        TextRenderer.DrawText(g, "سُبْحَانَ اللَّهِ وَبِحَمْدِهِ", _small, new Rectangle(card.X + 4, card.Y + 4, card.Width - 12, 28), P.Text, Ui.RtlCenter);
        TextRenderer.DrawText(g, "متفق عليه", _small, new Rectangle(card.X + 4, card.Y + 30, card.Width - 12, 24), P.SubText, Ui.RtlCenter);
        TextRenderer.DrawText(g, (_selected ? "✓ " : "") + P.Name, _title, new Rectangle(outer.X, card.Bottom + 4, outer.Width, outer.Bottom - card.Bottom - 6), P.Gold, Ui.RtlCenter);
        Ui.DrawFocus(g, ClientRectangle, ShowFocus);
    }

    protected override void Dispose(bool disposing) { if (disposing) { _title.Dispose(); _small.Dispose(); } base.Dispose(disposing); }
}

/// <summary>بوصلة القبلة: دائرة بالجهات الأربع وسهم ذهبي نحو الكعبة</summary>
public class QiblaCompass : Control
{
    double _deg;
    readonly Font _font = Theme.Font(9f, FontStyle.Bold);
    public QiblaCompass()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        AccessibleRole = AccessibleRole.Graphic;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public double Degrees
    {
        get => _deg;
        set { _deg = value; AccessibleName = $"اتجاه القبلة {Math.Round(value)} درجة من الشمال"; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int d = Math.Min(Width, Height) - 4, cx = Width / 2, cy = Height / 2, r = d / 2;
        using (var br = new SolidBrush(Theme.Bg)) g.FillEllipse(br, cx - r, cy - r, d, d);
        using (var pen = new Pen(Theme.Border, 2)) g.DrawEllipse(pen, cx - r, cy - r, d, d);
        string[] marks = { "ش", "ق", "ج", "غ" };   // شمال، شرق، جنوب، غرب
        for (int i = 0; i < 4; i++)
        {
            double a = i * Math.PI / 2;
            int tx = cx + (int)((r - 12) * Math.Sin(a)), ty = cy - (int)((r - 12) * Math.Cos(a));
            TextRenderer.DrawText(g, marks[i], _font, new Rectangle(tx - 12, ty - 10, 24, 20), i == 0 ? Theme.Gold : Theme.SubText, Ui.RtlCenter);
        }
        double rad = _deg * Math.PI / 180;
        var tip = new PointF(cx + (float)((r - 26) * Math.Sin(rad)), cy - (float)((r - 26) * Math.Cos(rad)));
        using (var pen = new Pen(Theme.Gold, 4) { EndCap = System.Drawing.Drawing2D.LineCap.ArrowAnchor }) g.DrawLine(pen, cx, cy, tip.X, tip.Y);
        using (var br = new SolidBrush(Theme.Gold)) g.FillEllipse(br, cx - 5, cy - 5, 10, 10);
        TextRenderer.DrawText(g, ArabicText.Num((int)Math.Round(_deg)) + "°", _font, new Rectangle(0, cy + 8, Width, 20), Theme.Text, Ui.RtlCenter);
    }

    protected override void Dispose(bool disposing) { if (disposing) _font.Dispose(); base.Dispose(disposing); }
}

/// <summary>بطاقة إعدادات: عنوان ثم صفوف (العنوان والوصف يميناً، العنصر يساراً) بارتفاع وتباعد موحّد</summary>
public class SettingsCard : Panel
{
    readonly TableLayoutPanel _table;
    readonly Font _labelFont = Theme.Font(10.5f, FontStyle.Bold), _descFont = Theme.Font(9f), _headFont = Theme.Font(12f, FontStyle.Bold);

    public SettingsCard(string title)
    {
        RightToLeft = RightToLeft.Yes;
        Padding = new Padding(16, 12, 16, 12);
        Margin = new Padding(0, 0, 0, 16);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.Card;
        _table = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2,
            RightToLeft = RightToLeft.Yes, BackColor = Theme.Card,
        };
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));   // يمين: العنوان والوصف
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));       // يسار: العنصر
        Controls.Add(_table);
        if (!string.IsNullOrEmpty(title))
        {
            var h = new Label { Text = title, Font = _headFont, ForeColor = Theme.Gold, AutoSize = true, Margin = new Padding(0, 0, 0, 8), UseMnemonic = false };
            _table.Controls.Add(h, 0, _table.RowCount++);
            _table.SetColumnSpan(h, 2);
        }
    }

    public void SetWidth(int w) { MinimumSize = new Size(w, 0); MaximumSize = new Size(w, 0); _table.MinimumSize = _table.MaximumSize = new Size(w - Padding.Horizontal, 0); }

    /// <summary>صف: عنوان + وصف رمادي قصير + عنصر التحكم</summary>
    public Control Row(string label, string desc, Control control)
    {
        var text = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 6, 12, 6), RightToLeft = RightToLeft.Yes, BackColor = Theme.Card };
        var l = new Label { Text = label, Font = _labelFont, ForeColor = Theme.Text, AutoSize = true, Margin = Padding.Empty, UseMnemonic = false };
        text.Controls.Add(l);
        if (!string.IsNullOrEmpty(desc))
            text.Controls.Add(new Label { Text = desc, Font = _descFont, ForeColor = Theme.SubText, AutoSize = true, Margin = new Padding(0, 2, 0, 0), UseMnemonic = false,
                                          MaximumSize = new Size(Math.Max(200, MaximumSize.Width - (control?.Width ?? 0) - 80), 0) });
        int row = _table.RowCount++;
        _table.Controls.Add(text, 0, row);
        if (control == null) { _table.SetColumnSpan(text, 2); return text; }
        control.AccessibleName ??= label;
        control.Anchor = AnchorStyles.Left;
        // عنصر عريض (أزرار مقسّمة طويلة مثلاً) ينزل إلى سطر خاص تحت عنوانه بدل أن يضغط عمود العناوين
        // لوحات AutoSize عرضها الفعلي لا يُعرف قبل التخطيط، فنقيس العرض المفضّل
        int controlWidth = control.AutoSize ? Math.Max(control.Width, control.PreferredSize.Width) : control.Width;
        if (controlWidth > (MaximumSize.Width - Padding.Horizontal) * 0.42)
        {
            _table.SetColumnSpan(text, 2);
            control.Margin = new Padding(0, 0, 0, 10);
            _table.Controls.Add(control, 0, _table.RowCount++);
            _table.SetColumnSpan(control, 2);
        }
        else
        {
            control.Margin = new Padding(0, 8, 0, 8);
            _table.Controls.Add(control, 1, row);
        }
        return text;
    }

    /// <summary>عنصر بعرض البطاقة كله (معاينة، شبكة ثيمات، أزرار)</summary>
    public void Full(Control c)
    {
        c.Margin = new Padding(0, 6, 0, 6);
        int row = _table.RowCount++;
        _table.Controls.Add(c, 0, row);
        _table.SetColumnSpan(c, 2);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using (var br = new SolidBrush(Parent?.BackColor ?? Theme.Bg)) e.Graphics.FillRectangle(br, ClientRectangle);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 12);
        using (var br = new SolidBrush(Theme.Card)) e.Graphics.FillPath(br, path);
        using (var pen = new Pen(Theme.Border)) e.Graphics.DrawPath(pen, path);
    }

    protected override void Dispose(bool disposing) { if (disposing) { _labelFont.Dispose(); _descFont.Dispose(); _headFont.Dispose(); } base.Dispose(disposing); }
}
