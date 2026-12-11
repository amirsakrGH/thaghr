using System.Drawing.Drawing2D;

namespace Thaghr;

/// <summary>
/// أساس كل الواجهات المرسومة يدوياً: تمرير مخصص (بدون AutoScroll ولا نقل بكسلات) فلا تظهر بقايا رسم قديمة،
/// وشريط تمرير نحيف بألوان التطبيق. المشتقات ترسم بإحداثيات المحتوى ثم تطرح ScrollY صراحةً.
/// </summary>
public abstract class ScrollCanvas : Control
{
    const int BarW = 8, BarPad = 4;
    public const int BarArea = BarW + BarPad * 2;

    int _scrollY, _contentH;
    bool _drag;
    int _dragDy;

    protected ScrollCanvas()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Bg;
        TabStop = true;
    }

    /// <summary>مقياس البكسلات الثابتة: DPI الشاشة × حجم خط الواجهة من الإعدادات (الخطوط تكبر بالاثنين)</summary>
    protected float K => DeviceDpi / 96f * Theme.Scale;
    protected int S(int v) => (int)Math.Round(v * K);

    protected int ScrollY => _scrollY;
    protected int ContentHeight
    {
        get => _contentH;
        set { _contentH = Math.Max(0, value); ClampScroll(); Invalidate(); }
    }

    /// <summary>منطقة المحتوى (يسار الشريط في الواجهة العربية)</summary>
    protected Rectangle Viewport => new(BarArea, 0, Math.Max(100, Width - BarArea), Height);

    protected int MaxScroll => Math.Max(0, _contentH - Height);

    protected void ResetScroll() { _scrollY = 0; Invalidate(); }

    protected void ScrollTo(int y)
    {
        int v = Math.Clamp(y, 0, MaxScroll);
        if (v == _scrollY) return;
        _scrollY = v;
        Invalidate();
        OnScrolled();
    }

    void ClampScroll() { if (_scrollY > MaxScroll) _scrollY = MaxScroll; }

    protected virtual void OnScrolled() { }
    protected virtual void Relayout() { }
    protected abstract void DrawContent(Graphics g);

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width == 0 || Height == 0) return;   // تصغير النافذة: لا نعيد التخطيط بحجم صفري فيضيع الموضع
        // نحفظ الموضع نسبةً لا بكسلات، لأن تغيّر العرض يعيد لفّ الأسطر فيتغير طول المحتوى
        double pos = _contentH > 0 ? _scrollY / (double)_contentH : 0;
        Relayout();
        _scrollY = (int)(pos * _contentH);
        ClampScroll();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawContent(g);
        DrawAccFocus(g);
        DrawBar(g);
    }

    // ───────────── قارئ الشاشة والتنقل بلوحة المفاتيح بين العناصر ─────────────

    /// <summary>عناصر يقرؤها قارئ الشاشة (الاسم + المستطيل بإحداثيات المحتوى). فارغة = تنقل بالتمرير فقط</summary>
    protected virtual IReadOnlyList<(string Name, Rectangle Bounds)> AccItems() => Array.Empty<(string, Rectangle)>();

    /// <summary>Enter على العنصر المحدد (فتح قصة، نسخ ذكر…)</summary>
    protected virtual void AccActivate(int index) { }

    int _acc = -1;

    /// <summary>ينقل التحديد إلى عنصر، يُظهره، ويُبلغ قارئ الشاشة ليقرأه</summary>
    void MoveAcc(int index, bool scroll = true)
    {
        var items = AccItems();
        if (items.Count == 0) return;
        _acc = Math.Clamp(index, 0, items.Count - 1);
        var r = items[_acc].Bounds;
        if (scroll && (r.Top < _scrollY || r.Bottom > _scrollY + Height)) ScrollTo(r.Top - Math.Max(0, (Height - r.Height) / 3));
        Invalidate();
        AccessibilityNotifyClients(AccessibleEvents.Focus, _acc);
        AccessibilityNotifyClients(AccessibleEvents.Selection, _acc);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        var items = AccItems();
        if (items.Count == 0) return;
        // أول عنصر ظاهر على الشاشة
        int first = 0;
        for (int i = 0; i < items.Count; i++) if (items[i].Bounds.Bottom > _scrollY) { first = i; break; }
        // العنصر المحدد سابقاً يُستعاد فقط إن كان ظاهراً؛ وإلا قفزنا إليه عند العودة للنافذة (Alt+Tab) فضاع موضع القراءة
        bool accVisible = _acc >= 0 && _acc < items.Count &&
                          items[_acc].Bounds.Bottom > _scrollY && items[_acc].Bounds.Top < _scrollY + Height;
        MoveAcc(accVisible ? _acc : first, scroll: false);   // عودة التركيز لا تحرّك التمرير أبداً
    }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    /// <summary>حلقة تركيز حول العنصر المحدد (عند استعمال لوحة المفاتيح فقط)</summary>
    void DrawAccFocus(Graphics g)
    {
        if (!Focused || !ShowFocusCues || _acc < 0) return;
        var items = AccItems();
        if (_acc >= items.Count) return;
        var r = items[_acc].Bounds;
        r.Offset(0, -_scrollY);
        r.Inflate(3, 3);
        using var pen = new Pen(Theme.Gold, 2f) { DashStyle = DashStyle.Dot };
        using var path = Theme.RoundRect(r, Ui.Radius + 2);
        g.DrawPath(pen, path);
    }

    protected override AccessibleObject CreateAccessibilityInstance() => new CanvasAccessible(this);

    sealed class CanvasAccessible : ControlAccessibleObject
    {
        readonly ScrollCanvas _c;
        public CanvasAccessible(ScrollCanvas c) : base(c) => _c = c;
        public override AccessibleRole Role => AccessibleRole.List;
        public override int GetChildCount() => _c.AccItems().Count;
        public override AccessibleObject GetChild(int index) =>
            index >= 0 && index < _c.AccItems().Count ? new ItemAccessible(_c, this, index) : null;
        public override AccessibleObject GetFocused() => _c._acc >= 0 && _c._acc < GetChildCount() ? GetChild(_c._acc) : base.GetFocused();
        public override AccessibleObject GetSelected() => GetFocused();
    }

    sealed class ItemAccessible : AccessibleObject
    {
        readonly ScrollCanvas _c;
        readonly AccessibleObject _parent;
        readonly int _i;
        public ItemAccessible(ScrollCanvas c, AccessibleObject parent, int i) { _c = c; _parent = parent; _i = i; }
        public override string Name => _c.AccItems()[_i].Name;
        public override AccessibleRole Role => AccessibleRole.ListItem;
        public override AccessibleObject Parent => _parent;
        public override AccessibleStates State =>
            AccessibleStates.Focusable | AccessibleStates.Selectable |
            (_i == _c._acc && _c.Focused ? AccessibleStates.Focused | AccessibleStates.Selected : 0);
        public override Rectangle Bounds
        {
            get { var r = _c.AccItems()[_i].Bounds; r.Offset(0, -_c._scrollY); return _c.RectangleToScreen(r); }
        }
        public override string DefaultAction => "فتح";
        public override void DoDefaultAction() => _c.AccActivate(_i);
        public override void Select(AccessibleSelection flags) => _c.MoveAcc(_i);
    }

    Rectangle Thumb()
    {
        if (MaxScroll <= 0) return Rectangle.Empty;
        int track = Height - 8;
        int h = Math.Max(36, (int)((long)track * Height / _contentH));
        int y = 4 + (int)((long)(track - h) * _scrollY / MaxScroll);
        return new Rectangle(BarPad, y, BarW, h);
    }

    void DrawBar(Graphics g)
    {
        var t = Thumb();
        if (t.IsEmpty) return;
        using var br = new SolidBrush(_drag ? Theme.Gold : Color.FromArgb(120, Theme.Gold));
        using var path = Theme.RoundRect(t, 4);
        g.FillPath(br, path);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        // ٢٣ بكسلاً لكل سطر من إعداد ويندوز «عدد الأسطر لكل نقرة» (الافتراضي ٣ ≈ ٧٠ بكسلاً كما كان)
        int lines = SystemInformation.MouseWheelScrollLines;
        ScrollTo(_scrollY - (lines < 0 ? e.Delta * Height / 120 : e.Delta * S(23) * Math.Max(1, lines) / 120));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left || e.X > BarArea) return;
        var t = Thumb();
        if (t.IsEmpty) return;
        if (t.Contains(e.Location) || (e.Y >= t.Y && e.Y <= t.Bottom)) { _drag = true; _dragDy = e.Y - t.Y; Invalidate(); }
        else ScrollTo(_scrollY + (e.Y < t.Y ? -Height : Height) * 9 / 10);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_drag) return;
        int track = Height - 8, h = Thumb().Height;
        if (track - h <= 0) return;
        int y = Math.Clamp(e.Y - _dragDy - 4, 0, track - h);
        ScrollTo((int)((long)MaxScroll * y / (track - h)));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag) { _drag = false; Invalidate(); }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        // إن كان للواجهة عناصر: الأسهم تنتقل عنصراً عنصراً (ويقرؤه قارئ الشاشة)، و Enter يفتحه
        if (AccItems().Count > 0)
            switch (e.KeyCode)
            {
                case Keys.Down: MoveAcc(_acc + 1); return;
                case Keys.Up: MoveAcc(_acc - 1); return;
                case Keys.Enter when _acc >= 0: AccActivate(_acc); return;
            }
        switch (e.KeyCode)
        {
            case Keys.Down: ScrollTo(_scrollY + 60); break;
            case Keys.Up: ScrollTo(_scrollY - 60); break;
            case Keys.PageDown: ScrollTo(_scrollY + Height * 9 / 10); break;
            case Keys.PageUp: ScrollTo(_scrollY - Height * 9 / 10); break;
            case Keys.Home: ScrollTo(0); break;
            case Keys.End: ScrollTo(MaxScroll); break;
        }
    }
}
