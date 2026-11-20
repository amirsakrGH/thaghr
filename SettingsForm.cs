namespace GundiBatout;

public class SettingsForm : Form
{
    static readonly (string Key, string Name)[] Sections =
    {
        (Database.Prophets, "قصص الأنبياء"),
        (Database.Battles, "البطولات الإسلامية"),
        (Database.Seerah, "السيرة النبوية"),
        (Database.Companion, "رفيق الميدان"),
    };

    readonly Panel _body = new() { Dock = DockStyle.Fill, AutoScroll = true };
    readonly Panel _footer = new() { Dock = DockStyle.Bottom, Height = 64 };

    readonly NumericUpDown _interval = new() { Minimum = 1, Maximum = 240, Value = Settings.IntervalMinutes, Width = 90 };
    readonly CheckBox _notify = new() { Text = "تفعيل الإشعارات الدورية", Checked = Settings.NotificationsEnabled, AutoSize = true };
    readonly CheckBox _dark = new() { Text = "الوضع الداكن (مريح للعين)", Checked = Settings.DarkMode, AutoSize = true };
    readonly CheckBox _startup = new() { Text = "تشغيل التطبيق مع ويندوز (في الخلفية)", Checked = Settings.RunAtStartup, AutoSize = true };
    readonly CheckBox _track = new() { Text = "تفعيل خاصية «مقروء» وحفظ آخر ما قرأت", Checked = Settings.TrackRead, AutoSize = true };
    readonly CheckBox _showRead = new() { Text = "إظهار علامة «✓ مقروء» في الفهارس", Checked = Settings.ShowReadBadge, AutoSize = true };
    readonly CheckBox _fav = new() { Text = "تفعيل المفضلة (زر ★ وعرض المفضلة فقط)", Checked = Settings.FavoritesEnabled, AutoSize = true };
    readonly CheckBox _fontBtns = new() { Text = "إظهار أزرار تكبير/تصغير الخط في صفحة القراءة", Checked = Settings.FontButtons, AutoSize = true };
    readonly Dictionary<string, CheckBox> _secChecks = new();
    readonly ComboBox _resetCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };

    public SettingsForm()
    {
        Text = "الإعدادات";
        Icon = Theme.MakeIcon();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        RightToLeft = RightToLeft.Yes;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = Theme.Font(11f);
        ClientSize = new Size(510, 640);

        _body.BackColor = Theme.Bg;
        _footer.BackColor = Theme.Sidebar;
        Controls.Add(_body);
        Controls.Add(_footer);

        // ───── عام ─────
        var lbl = new Label { Text = "التذكير كل (بالدقائق):", AutoSize = true, Location = new Point(310, 28) };
        _interval.Location = new Point(200, 24);
        _interval.BackColor = Theme.Card;
        _interval.ForeColor = Theme.Text;
        _notify.Location = new Point(220, 70);
        _dark.Location = new Point(220, 105);
        _startup.Location = new Point(160, 140);

        // ───── القراءة ─────
        var sep1 = Separator(182);
        var head1 = Header("القراءة (القصص والبطولات والسيرة)", 196);
        _track.Location = new Point(120, 230);
        _showRead.Location = new Point(160, 262);
        _track.CheckedChanged += (_, _) => UpdateEnabled();

        var secLbl = new Label { Text = "تسجيل «مقروء» في هذه الأقسام فقط:", AutoSize = true, Location = new Point(240, 300), ForeColor = Theme.SubText };
        int i = 0;
        foreach (var (key, name) in Sections)
        {
            var cb = new CheckBox { Text = name, AutoSize = true, Checked = Settings.TrackedSections.Contains(key),
                                    ForeColor = Theme.Text, Location = new Point(i % 2 == 0 ? 320 : 190, 332 + (i / 2) * 32) };
            _secChecks[key] = cb;
            Controls.Remove(cb);
            _body.Controls.Add(cb);
            i++;
        }

        var resetLbl = new Label { Text = "تصفير علامات «مقروء» لقسم:", AutoSize = true, Location = new Point(280, 410) };
        foreach (var (key, name) in Sections) _resetCombo.Items.Add(name);
        _resetCombo.SelectedIndex = 0;
        _resetCombo.Location = new Point(190, 440);
        _resetCombo.BackColor = Theme.Card;
        _resetCombo.ForeColor = Theme.Text;
        var resetOne = Btn("تصفير", new Point(70, 436), new Size(110, 34));
        resetOne.Click += (_, _) =>
        {
            var (key, name) = Sections[_resetCombo.SelectedIndex];
            if (Confirm("سيتم مسح علامات «مقروء» وآخر موضع قراءة في قسم «" + name + "» فقط. متأكد؟"))
                Database.ClearProgress(key);
        };
        var resetAll = Btn("تصفير كل الأقسام", new Point(190, 482), new Size(220, 34));
        resetAll.Click += (_, _) =>
        {
            if (Confirm("سيتم مسح علامات «مقروء» وآخر موضع قراءة في كل الأقسام. متأكد؟")) Database.ClearProgress();
        };

        // ───── المفضلة والخط ─────
        var sep2 = Separator(534);
        var head2 = Header("المفضلة وحجم الخط", 548);
        _fav.Location = new Point(100, 582);
        _fontBtns.Location = new Point(60, 614);
        var clearFav = Btn("مسح كل المفضلة", new Point(250, 654), new Size(160, 34));
        clearFav.Click += (_, _) => { if (Confirm("سيتم حذف كل القصص من المفضلة. متأكد؟")) Database.ClearFavorites(); };
        var resetFont = Btn("حجم الخط الافتراضي", new Point(60, 654), new Size(180, 34));
        resetFont.Click += (_, _) => Settings.SaveReaderScale(1.0);
        _fav.CheckedChanged += (_, _) => UpdateEnabled();

        foreach (var c in new[] { _notify, _dark, _startup, _track, _showRead, _fav, _fontBtns }) c.ForeColor = Theme.Text;

        _body.Controls.AddRange(new Control[] { lbl, _interval, _notify, _dark, _startup, sep1, head1, _track, _showRead,
            secLbl, resetLbl, _resetCombo, resetOne, resetAll, sep2, head2, _fav, _fontBtns, clearFav, resetFont });
        _body.AutoScrollMinSize = new Size(0, 710);

        // ───── أزرار الحفظ ─────
        var ok = new Button { Text = "حفظ", DialogResult = DialogResult.OK, Size = new Size(110, 38), Location = new Point(310, 13),
                              FlatStyle = FlatStyle.Flat, BackColor = Theme.Gold, ForeColor = Color.FromArgb(13, 22, 38) };
        var cancel = new Button { Text = "إلغاء", DialogResult = DialogResult.Cancel, Size = new Size(110, 38), Location = new Point(190, 13),
                                  FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text };
        ok.FlatAppearance.BorderSize = 0;
        cancel.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) => Apply();
        _footer.Controls.AddRange(new Control[] { ok, cancel });
        AcceptButton = ok;
        CancelButton = cancel;

        UpdateEnabled();
    }

    void UpdateEnabled()
    {
        _showRead.Enabled = _track.Checked;
        foreach (var cb in _secChecks.Values) cb.Enabled = _track.Checked;
    }

    Label Separator(int y) => new() { BorderStyle = BorderStyle.Fixed3D, Height = 2, Width = 390, Location = new Point(35, y) };

    Label Header(string text, int y) => new() { Text = text, AutoSize = true, ForeColor = Theme.Gold,
                                                Font = Theme.Font(11f, FontStyle.Bold), Location = new Point(200, y) };

    Button Btn(string text, Point loc, Size size)
    {
        var b = new Button { Text = text, Location = loc, Size = size, FlatStyle = FlatStyle.Flat, BackColor = Theme.Card,
                             ForeColor = Theme.Text, Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    static bool Confirm(string msg) =>
        MessageBox.Show(msg, "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2,
            MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign) == DialogResult.Yes;

    void Apply()
    {
        Settings.IntervalMinutes = (int)_interval.Value;
        Settings.NotificationsEnabled = _notify.Checked;
        Settings.DarkMode = _dark.Checked;
        Settings.RunAtStartup = _startup.Checked;
        Settings.TrackRead = _track.Checked;
        Settings.ShowReadBadge = _showRead.Checked;
        Settings.FavoritesEnabled = _fav.Checked;
        Settings.FontButtons = _fontBtns.Checked;
        Settings.TrackedSections = new HashSet<string>(_secChecks.Where(kv => kv.Value.Checked).Select(kv => kv.Key));
        Settings.Save();
    }
}
