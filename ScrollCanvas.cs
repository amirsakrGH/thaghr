using System.Drawing.Drawing2D;

namespace GundiBatout;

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
        Relayout();
        ClampScroll();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawContent(g);
        DrawBar(g);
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
        ScrollTo(_scrollY - e.Delta * 70 / 120);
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
        keyData is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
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
