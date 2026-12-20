using System.Drawing.Drawing2D;
using System.Globalization;
using System.Security.Principal;
using ClosedXML.Excel;
using PdfSharp.Pdf;
using PdfSharp.Drawing;

using static BankSystem.PaintKit;
namespace BankSystem;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        using var shell = new Workspace();
        if (args.Length == 2 && args[0] == "--check") { shell.Test(args[1]); return; }
        Application.Run(shell);
    }
}
internal static class PaintKit
{
    public static Color Hex(int v) => Color.FromArgb(255, Color.FromArgb(v));
    public static readonly Color Navy = Hex(0x091930), Gold = Hex(0xF3C865), Indigo = Hex(0x4439A3), White = Color.White;
    public static Font Face(float n, bool bold = false) => new("Segoe UI", n, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    public static GraphicsPath PathFor(Rectangle r, int radius)
    {
        var p = new GraphicsPath(); var d = radius * 2;
        p.AddArc(r.Left, r.Top, d, d, 180, 90); p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
    }
}


internal sealed class Surface : Panel
{
    public Color Tint, End;
    public int Radius = 16;
    public Surface() { DoubleBuffered = true; ResizeRedraw = true; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Width < 2 || Height < 2) return;
        using var path = PathFor(ClientRectangle, Math.Min(Radius, Math.Min(Width, Height) / 2));
        using var b = new LinearGradientBrush(ClientRectangle, Tint, End.IsEmpty ? Tint : End, 25f);
        g.FillPath(b, path); g.SetClip(path);
        if (!End.IsEmpty)
        {
            using var pen = new Pen(Color.FromArgb(40, White), 1.2f);
            for (int i = 0; i < 18; i++) g.DrawEllipse(pen, Width - Width / 3 + i * 5, -15 - i * 3, Width / 2, Height * 2);
        }
    }
}
internal sealed class ActionButton : Button
{
    public Color Fill;
    bool hot;
    public ActionButton() { FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand; DoubleBuffered = true; UseVisualStyleBackColor = false; }
    protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hot = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 5 || Height < 5) return;
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = PathFor(new Rectangle(1, 1, Width - 2, Height - 2), Math.Min(12, Height / 3));
        using var b = new SolidBrush(Fill); g.FillPath(b, path);
        if (hot || Focused) { using var p = new Pen(Fill == Gold ? Indigo : Gold, 2); g.DrawPath(p, path); }
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? ForeColor : Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}
internal sealed class Workspace : Form
{
    readonly BankDb db = new();
    readonly Banking bank;
    readonly string user = WindowsIdentity.GetCurrent().Name;
    readonly string[] pages = ["Dashboard", "Clients", "Transactions", "History", "Reports", "Settings"];
    bool collapsed = true;
    bool dark, signed, busy, initialized;
    string page = "Dashboard", message = "";
    Color bg => dark ? Hex(0x0c1527) : Hex(0xf3f5fb);
    Color paper => dark ? Hex(0x172844) : White;
    Color text => dark ? White : Navy;
    Color muted => dark ? Hex(0xb1c3db) : Hex(0x55657e);
    Color link => dark ? Gold : Indigo;
    int W, H, L, B;
    DataGridView? grid;
    List<Client> clients = [];
    List<Movement> history = [];
    readonly System.Windows.Forms.Timer layoutTimer = new() { Interval = 110 }, toast = new() { Interval = 3600 }, motion = new() { Interval = 16 };
    readonly List<(Label view, decimal value, string format)> counters = [];
    int tick;
    Label? status;
    bool testing;
    public Workspace()
    {
        bank = new Banking(db); Text = "Bank System"; AutoScaleMode = AutoScaleMode.None; DoubleBuffered = true;
        MinimumSize = new Size(588, 660); StartPosition = FormStartPosition.CenterScreen;
        var area = Screen.PrimaryScreen!.WorkingArea; ClientSize = new(Math.Min(1280, area.Width - 40), Math.Min(820, area.Height - 90));
        layoutTimer.Tick += (_, _) => { layoutTimer.Stop(); Render(); };
        Resize += (_, _) => { if (!testing) { layoutTimer.Stop(); layoutTimer.Start(); } };
        toast.Tick += (_, _) => { toast.Stop(); message = ""; if (status != null && !status.IsDisposed) status.Text = ""; };
        motion.Tick += (_, _) => { tick++; foreach (var (label, value, format) in counters) label.Text = (value * (1m - (decimal)Math.Pow(1 - Math.Min(1, tick / 18d), 3))).ToString(format); if (tick >= 18) motion.Stop(); };
        Shown += (_, _) => Render();
    }
    protected override void Dispose(bool disposing) { if (disposing) { db.Dispose(); layoutTimer.Dispose(); toast.Dispose(); motion.Dispose(); } base.Dispose(disposing); }
    T Put<T>(Control parent, T t, int x, int y, int w, int h) where T : Control
    {
        t.SetBounds(x, y, w, h); parent.Controls.Add(t); return t;
    }
    Label LabelAt(Control p, string label, int x, int y, int w, int h, int size = 16, bool bold = false, Color? color = null, ContentAlignment align = ContentAlignment.MiddleLeft) =>
    Put(p, new Label { Text = label, Font = Face(size, bold), ForeColor = color ?? text, BackColor = Color.Transparent, TextAlign = align, AutoEllipsis = true, UseMnemonic = false }, x, y, w, h);
    ActionButton Btn(Control p, string label, int x, int y, int w, int h, Action run, Color? fill = null, Color? ink = null, int size = 16)
    {
        var b = Put(p, new ActionButton { Text = label, Fill = fill ?? paper, ForeColor = ink ?? link, BackColor = p.BackColor, Font = Face(size, true) }, x, y, w, h);
        b.Click += (_, _) => Guard(run); return b;
    }
    void Guard(Action run)
    {
        if (busy) return; busy = true;
        try { run(); }
        catch (Exception ex)
        {
            db.ChangeTracker.Clear(); if (testing) throw;
            MessageBox.Show(this, ex is Rule ? ex.Message : "Operation failed. Check SQL Server, Windows permissions and the selected file path.\n" + ex.GetBaseException().Message, "Bank System", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { busy = false; }
    }
    void OpenSession() { if (!initialized) { db.Initialize(); initialized = true; } RefreshData(); signed = true; page = "Dashboard"; Render(); }
    void RefreshData() { clients = bank.Clients(); history = bank.History(); }
    void Navigate(string target) { RefreshData(); page = target; message = ""; Render(); }
    void Updated(string info) { RefreshData(); message = info; Render(); toast.Start(); }
    void Render()
    {
        if (IsDisposed || WindowState == FormWindowState.Minimized) return;
        SuspendLayout(); motion.Stop(); counters.Clear(); grid = null; status = null;
        while (Controls.Count > 0) Controls[0].Dispose();
        W = ClientSize.Width; H = ClientSize.Height; BackColor = bg;
        if (!signed)
        {
            int x = W / 2 - 222, y = H / 2 - 210;
            var card = Put(this, new Surface { Tint = Navy, End = Indigo, BackColor = bg }, x, y, 444, 282);
            LabelAt(card, "BANK SYSTEM", 32, 26, 360, 36, 19, true, Gold);
            LabelAt(card, "Welcome back", 32, 98, 375, 64, 38, true, White);
            LabelAt(card, "Continue with your Windows account", 32, 173, 380, 35, 17, false, White);
            LabelAt(card, user, 32, 211, 380, 36, 18, true, Gold);
            var sign = Btn(this, "Sign in with Windows", x, y + 302, 444, 60, OpenSession, Gold, Navy, 18);
            AcceptButton = sign;
            LabelAt(this, "SQL Server   /   BankSystemV2", x, y + 375, 444, 34, 15, false, muted, ContentAlignment.MiddleCenter);
            ResumeLayout(false); return;
        }
        AcceptButton = null;
        bool narrow = W < 1000 || collapsed;
        int nav = narrow ? 82 : 220;
        var rail = Put(this, new Panel { BackColor = Navy }, 0, 0, nav, H);
        LabelAt(rail, narrow ? "BS" : "Bank System", narrow ? 20 : 24, 25, nav - 24, 45, 25, true, Gold);
        var toggle = Btn(rail, narrow ? "☰" : "☰   Workspace", 10, 85, nav - 20, 40, () => { if (W < 1000) ShowNavigation(); else { collapsed = !collapsed; Render(); } }, Navy, Hex(0xb4c3de), 15);
        toggle.Name = "WorkspaceToggle";
        toggle.AccessibleName = W < 1000 ? "Open navigation" : collapsed ? "Expand workspace" : "Collapse workspace";
        string[] icons = ["▦", "☷", "⇄", "◷", "▤", "⚙"];
        for (int i = 0; i < pages.Length; i++) { string s = pages[i]; var b = Btn(rail, narrow ? icons[i] : s, 12, 140 + i * 56, nav - 24, 48, () => Navigate(s), s == page ? Gold : Navy, s == page ? Navy : White, narrow ? 23 : 16); b.AccessibleName = s; b.Font = narrow ? new Font("Segoe UI Symbol", 21, GraphicsUnit.Pixel) : b.Font; }
        if (!narrow) LabelAt(rail, "●   SQL Server", 28, H - 122, 177, 35, 15, true, Gold);
        Btn(rail, narrow ? "Exit" : "Sign out", 12, H - 73, nav - 24, 46, () => { signed = false; message = ""; clients.Clear(); history.Clear(); Render(); }, Hex(0x192e4a), White, 15);
        int gap = W < 900 ? 15 : 32;
        L = nav + gap; B = W - L - gap;
        LabelAt(this, page, L, 18, B - 160, 53, W < 750 ? 23 : 32, true);
        Btn(this, dark ? "Light mode" : "Dark mode", L + B - 128, 25, 128, 40, () => { dark = !dark; Render(); }, paper, link, 14);
        status = LabelAt(this, message, L, 68, B, 26, 14, true, dark ? Gold : Indigo);
        if (page == "Dashboard")
        {
            int cw = (B - 24) / 3;
            Stat("Total balance", clients.Sum(c => c.Balance), 0, Navy, Hex(0x204478), "C2");
            Stat("Active clients", clients.Count, 1, Indigo, Hex(0x6657c8), "N0");
            Stat("Transactions", history.Count, 2, Gold, Hex(0xe5aa3a), "N0");
            void Stat(string title, decimal value, int i, Color start, Color end, string format)
            {
                var card = Put(this, new Surface { Tint = start, End = end, BackColor = bg }, L + i * (cw + 12), 101, cw, 126);
                int pad = cw < 190 ? 8 : 18;
                LabelAt(card, title, pad, 15, cw - pad * 2, 32, cw < 190 ? 13 : 16, true, i == 2 ? Navy : White);
                string amount = value.ToString(format);
                var counter = LabelAt(card, amount, pad, 52, cw - pad * 2, 55, Math.Clamp((cw - 2 * pad) * 15 / Math.Max(1, amount.Length * 10), 13, 32), true, i == 2 ? Navy : White);
                counters.Add((counter, value, format));
            }
            if (!testing) { tick = 0; motion.Start(); }
            string[] acts = ["Deposit", "Withdraw", "Transfer", "Add client"];
            for (int i = 0; i < 4; i++) { var s = acts[i]; Btn(this, s, L + i * ((B + 9) / 4), 245, (B + 9) / 4 - 9, 54, () => { if (s == "Add client") Editor(null); else Transact(s); }, paper, link, B < 600 ? 13 : 16); }
            LabelAt(this, "Client balances", L, 312, B - 145, 47, 21, true);
            Btn(this, "View clients", L + B - 140, 316, 140, 40, () => Navigate("Clients"), Indigo, White, 14);
            Table(372, false);
        }
        else if (page == "Clients")
        {
            Btn(this, "Add client", L, 103, 124, 46, () => Editor(null), Gold, Navy);
            Btn(this, "Edit", L + 134, 103, 88, 46, () => Editor(Selected()));
            Btn(this, "Delete", L + 232, 103, 102, 46, Archive, paper, dark ? Hex(0xff92a6) : Hex(0xaa2540));
            Btn(this, "Refresh", L + B - 100, 103, 100, 46, () => Navigate(page));
            Search(false);
        }
        else if (page == "History")
        {
            LabelAt(this, "Select a row to view the receipt.", L, 104, B - 130, 42, 16, false, muted);
            Btn(this, "Receipt", L + B - 119, 102, 119, 45, () => Receipt(grid?.CurrentRow?.Tag as Movement ?? throw new Rule("Select a transaction.")), Gold, Navy);
            Search(true);
        }
        else if (page == "Settings")
        {
            LabelAt(this, "Windows account", L, 126, B, 32, 15, true, muted);
            LabelAt(this, user, L, 167, B, 45, 23, true);
            LabelAt(this, "SQL Server   /   " + BankDb.Server + "   /   BankSystemV2", L, 229, B, 38, 17, true);
            LabelAt(this, "USD   •   Fictional account records only", L, 276, B, 40, 16, false, muted);
            Btn(this, "Refresh data", L, 350, 180, 52, () => Updated("Data refreshed."), Gold, Navy);
        }
        else if (page == "Transactions")
        {
            LabelAt(this, "Choose an operation", L, 110, B, 45, 21, true);
            int y = 182; foreach (var s in new[] { "Deposit", "Withdraw", "Transfer" }) { Btn(this, s, L, y, B, 74, () => Transact(s), s == "Transfer" ? Gold : paper, s == "Transfer" ? Navy : link, 20); y += 90; }
        }
        else Reports();
        ResumeLayout(false);
    }
    void ShowNavigation()
    {
        var m = new ContextMenuStrip();
        foreach (var p in pages) m.Items.Add(p, null, (_, _) => Guard(() => Navigate(p)));
        m.Closed += (_, _) => m.Dispose(); m.Show(this, new Point(78, 110));
    }
    void Search(bool movements)
    {
        var search = Put(this, new TextBox { PlaceholderText = movements ? "Search account, transaction or operation" : "Search account, name or phone", Font = Face(19), BackColor = paper, ForeColor = text }, L, 172, B, 38);
        Table(222, movements);
        search.TextChanged += (_, _) => Fill(movements, search.Text.Trim());
    }
    void Table(int y, bool movements)
    {
        var v = Put(this, new DataGridView { ReadOnly = true, BorderStyle = BorderStyle.None, BackgroundColor = paper, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, AllowUserToResizeRows = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, ColumnHeadersHeight = 46, ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None, EnableHeadersVisualStyles = false, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal, GridColor = bg, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill }, L, y, B, H - y - 22);
        grid = v;
        v.DefaultCellStyle = new DataGridViewCellStyle { Font = Face(B < 650 ? 14 : 16), BackColor = paper, ForeColor = text, SelectionBackColor = dark ? Indigo : Hex(0xe8e6ff), SelectionForeColor = text, Padding = new Padding(6, 0, 6, 0) };
        v.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { Font = Face(13, true), BackColor = paper, ForeColor = muted, SelectionBackColor = paper, Padding = new Padding(6, 0, 6, 0) };
        v.RowTemplate.Height = 49;
        string[] headers = movements ? ["DATE", "TYPE", "ACCOUNT", "TO", "AMOUNT"] : ["ACCOUNT", "CLIENT", "PHONE", "BALANCE"];
        foreach (var h in headers) { v.Columns.Add(h, h); var c = v.Columns[h]!; c.SortMode = DataGridViewColumnSortMode.NotSortable; c.MinimumWidth = h == "DATE" ? 143 : 100; }
        if (!movements && B < 595) v.Columns["PHONE"]!.Visible = false;
        v.Columns[headers.Length - 1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        v.Columns[headers.Length - 1].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        v.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Guard(() => { if (movements) Receipt((Movement)v.Rows[e.RowIndex].Tag!); else Editor(Selected()); }); };
        Fill(movements, "");
    }
    void Fill(bool movements, string q)
    {
        var v = grid!; v.Rows.Clear();
        if (movements)
        {
            foreach (var m in history.Where(m => $"{m.Id} {m.Account} {m.Operation} {m.Destination}".Contains(q, StringComparison.OrdinalIgnoreCase)))
            {
                v.Rows[v.Rows.Add(Local(m), m.Operation, m.Account, m.Destination ?? "—", m.Amount.ToString("C2"))].Tag = m;
            }
        }
        else foreach (var c in clients.Where(c => $"{c.Account} {c.Name} {c.Phone}".Contains(q, StringComparison.OrdinalIgnoreCase)))
        {
            v.Rows[v.Rows.Add(c.Account, c.Name, c.Phone, c.Balance.ToString("C2"))].Tag = c;
        }
        if (v.Rows.Count == 0) status!.Text = movements ? "No matching transactions." : "No matching clients.";
        else if (status != null) status.Text = message;
    }
    Client Selected() => grid?.CurrentRow?.Tag as Client ?? throw new Rule("Select a client first.");
    string Local(Movement m) => DateTime.SpecifyKind(m.CreatedUtc, DateTimeKind.Utc).ToLocalTime().ToString("dd MMM HH:mm");
    void Receipt(Movement m) => MessageBox.Show(this, $"{m.Operation}    {m.Amount:C2}\nAccount   {m.Account}\n{(m.Destination == null ? "" : "Recipient   " + m.Destination + "\n")}Balance after   {m.BalanceAfter:C2}\n{Local(m)}    {m.Operator}\nReference   {m.Id}", "Transaction receipt");
    void Archive()
    {
        var c = Selected();
        if (MessageBox.Show(this, $"Archive {c.Name} ({c.Account})? The history will be retained.", "Delete client", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        bank.Edit(c, c.Name, c.Phone, true); Updated("Client archived.");
    }
    static decimal Amount(string raw)
    {
        if (!decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)) throw new Rule("Enter a number using a decimal point.");
        return n;
    }
    Control Input(string value = "", bool locked = false) => new TextBox { Text = value, ReadOnly = locked };
    void Dialog(string title, (string name, Control field)[] fields, Func<bool> submit)
    {
        using var d = new Form { Text = title, StartPosition = FormStartPosition.CenterParent, BackColor = bg, ClientSize = new Size(452, fields.Length * 78 + 171), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        LabelAt(d, title, 24, 15, 400, 42, 23, true);
        int y = 66;
        foreach (var item in fields)
        {
            LabelAt(d, item.name, 24, y, 404, 25, 15, true, muted);
            item.field.Font = Face(18); item.field.BackColor = paper; item.field.ForeColor = text; item.field.AccessibleName = item.name;
            Put(d, item.field, 24, y + 30, 404, 36); y += 78;
        }
        var error = LabelAt(d, "", 24, y, 410, 36, 14, true, dark ? Gold : Indigo);
        var cancel = Btn(d, "Cancel", 24, y + 43, 150, 47, () => { }); cancel.DialogResult = DialogResult.Cancel; d.CancelButton = cancel;
        var ok = Btn(d, "Continue", 185, y + 43, 243, 47, () => { }, Gold, Navy); d.AcceptButton = ok;
        ok.Click += (_, _) =>
        {
            ok.Enabled = false;
            try { if (submit()) d.DialogResult = DialogResult.OK; }
            catch (Rule ex) { error.Text = ex.Message; }
            catch (Exception ex) { db.ChangeTracker.Clear(); error.Text = "Could not save. " + ex.GetBaseException().Message; }
            finally { ok.Enabled = true; }
        };
        if (d.ShowDialog(this) == DialogResult.OK) Updated(title + " completed.");
    }
    void Editor(Client? original)
    {
        var id = Input(original?.Account ?? "", original != null); var name = Input(original?.Name ?? ""); var phone = Input(original?.Phone ?? ""); var opening = Input(original?.Balance.ToString("F2") ?? "0.00", original != null);
        Dialog(original == null ? "Add client" : "Edit client", [("Account number", id), ("Full name", name), ("Phone", phone), (original == null ? "Opening balance (USD)" : "Balance (read only)", opening)], () =>
        {
            if (original == null) bank.Add(id.Text.Trim(), name.Text, phone.Text.Trim(), Amount(opening.Text));
            else bank.Edit(original, name.Text, phone.Text.Trim()); return true;
        });
    }
    void Transact(string kind)
    {
        if (clients.Count < (kind == "Transfer" ? 2 : 1)) throw new Rule("Add more clients to continue.");
        ComboBox Accounts(int selected)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var c in clients) box.Items.Add($"{c.Account}    {c.Name}    {c.Balance:C2}");
            box.SelectedIndex = selected; return box;
        }
        var source = Accounts(0); var amount = Input(); var to = kind == "Transfer" ? Accounts(1) : null;
        List<(string, Control)> rows = [("Account", source)];
        if (to != null) rows.Add(("Recipient", to)); rows.Add(("Amount (USD)", amount));
        var reference = Guid.NewGuid();
        Dialog(kind, rows.ToArray(), () =>
        {
            var n = Amount(amount.Text); Rules.Amount(n);
            var c = clients[source.SelectedIndex]; var recipient = to == null ? null : clients[to.SelectedIndex];
            if (c == recipient) throw new Rule("Select a different recipient.");
            string prompt = $"{kind} {n:C2}\nAccount   {c.Account}   {c.Name}" + (recipient == null ? "" : $"\nTo   {recipient.Account}   {recipient.Name}");
            if (MessageBox.Show(Form.ActiveForm, prompt, "Confirm transaction", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return false;
            bank.Post(reference, kind, c.Account, n, recipient?.Account); return true;
        });
    }
    void Reports()
    {
        LabelAt(this, "Balance distribution", L, 104, B, 40, 23, true);
        decimal max = clients.Select(c => c.Balance).DefaultIfEmpty(0).Max();
        int y = 166;
        foreach (var c in clients.OrderByDescending(c => c.Balance).Take(5))
        {
            LabelAt(this, c.Name, L, y, 132, 34, 15, true);
            Put(this, new Panel { BackColor = dark ? Gold : Indigo }, L + 140, y + 10, max > 0 ? (int)((B - 296) * c.Balance / max) : 0, 14);
            LabelAt(this, c.Balance.ToString("C2"), L + B - 151, y, 151, 34, 15, true, text, ContentAlignment.MiddleRight);
            y += 53;
        }
        LabelAt(this, "All clients   /   " + clients.Sum(c => c.Balance).ToString("C2"), L, 443, B, 40, 20, true);
        Btn(this, "Export Excel", L, 508, 184, 56, () => Export(false), Gold, Navy);
        Btn(this, "Export PDF", L + 196, 508, 184, 56, () => Export(true));
    }
    void Export(bool pdf)
    {
        using var dlg = new SaveFileDialog { FileName = "Bank-System-" + DateTime.Now.ToString("yyyyMMdd"), Filter = pdf ? "PDF|*.pdf" : "Excel|*.xlsx" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        WriteReport(dlg.FileName, pdf); Updated("Report saved.");
    }
    void WriteReport(string file, bool pdf)
    {
        if (!pdf)
        {
            using var wb = new XLWorkbook(); var sheet = wb.AddWorksheet("Clients");
            sheet.Cell(1, 1).InsertData(new[] { new[] { "Account", "Client", "Phone", "Balance (USD)" } });
            int row = 2;
            foreach (var c in clients) { sheet.Cell(row, 1).Value = c.Account; sheet.Cell(row, 2).Value = c.Name; sheet.Cell(row, 3).Value = c.Phone; sheet.Cell(row, 4).Value = c.Balance; row++; }
            sheet.Cell(row, 1).Value = "Total"; sheet.Cell(row, 4).Value = clients.Sum(c => c.Balance);
            sheet.Column(4).Style.NumberFormat.Format = "#,##0.00"; sheet.Row(1).Style.Font.Bold = true; sheet.Columns().AdjustToContents();
            var log = wb.AddWorksheet("History"); log.Cell(1, 1).InsertData(new[] { new[] { "Date (UTC)", "Operation", "Account", "To", "USD", "Reference" } });
            row = 2; foreach (var m in history) { log.Cell(row, 1).Value = m.CreatedUtc.ToString("u"); log.Cell(row, 2).Value = m.Operation; log.Cell(row, 3).Value = m.Account; log.Cell(row, 4).Value = m.Destination ?? ""; log.Cell(row, 5).Value = m.Amount; log.Cell(row, 6).Value = m.Id.ToString(); row++; }
            log.Row(1).Style.Font.Bold = true; log.Columns().AdjustToContents(); wb.SaveAs(file); return;
        }
        using var doc = new PdfDocument(); var font = new XFont("Segoe UI", 11); var bold = new XFont("Segoe UI", 17, XFontStyleEx.Bold);
        int start = 0;
        do
        {
            var p = doc.AddPage(); p.Size = PdfSharp.PageSize.A4;
            using var g = XGraphics.FromPdfPage(p);
            g.DrawString("Bank System   /   Client balances", bold, XBrushes.MidnightBlue, 36, 52);
            g.DrawString($"USD    {DateTime.Today:dd MMM yyyy}      Total   {clients.Sum(c => c.Balance):N2}", font, XBrushes.MidnightBlue, 36, 82);
            int y = 123;
            foreach (var c in clients.Skip(start).Take(26))
            {
                g.DrawString(c.Account, font, XBrushes.Black, 36, y); string s = c.Name;
                while (s.Length > 0 && g.MeasureString(s, font).Width > 191) s = s[..^1];
                g.DrawString(s, font, XBrushes.Black, 119, y); g.DrawString(c.Phone, font, XBrushes.Black, 327, y); g.DrawString(c.Balance.ToString("N2"), font, XBrushes.Black, 455, y); y += 25;
            }
            start += 26;
        } while (start < clients.Count); doc.Save(file);
    }
    public void Test(string dir)
    {
        testing = true; Directory.CreateDirectory(dir); StartPosition = FormStartPosition.Manual; Location = new Point(-8000, -8000); ShowInTaskbar = false; Show();
        void Grab(string name)
        {
            Application.DoEvents();
            using var b = new Bitmap(Width, Height); DrawToBitmap(b, new Rectangle(Point.Empty, Size)); b.Save(Path.Combine(dir, name + ".png"));
        }
        Grab("login");
        ClientSize = new Size(1280, 820);
        OpenSession();
        Button Toggle() => (Button)Controls.Find("WorkspaceToggle", true).Single();
        if (Toggle().Parent!.Width != 82) throw new Exception("Workspace should start collapsed");
        Grab("dashboard");
        Toggle().PerformClick();
        if (Toggle().Parent!.Width != 220) throw new Exception("Workspace did not expand");
        Toggle().PerformClick();
        if (Toggle().Parent!.Width != 82) throw new Exception("Workspace did not collapse");
        Navigate("Clients"); Grab("clients");
        var find = Controls.OfType<TextBox>().Single(); find.Text = "100002"; if (grid!.RowCount != 1 || Selected().Account != "100002") throw new Exception("Search failed");
        Navigate("Reports"); Grab("reports"); WriteReport(Path.Combine(dir, "clients.pdf"), true); WriteReport(Path.Combine(dir, "clients.xlsx"), false);
        dark = true; ClientSize = new Size(690, 720); Navigate("Dashboard"); Grab("compact"); ClientSize = new Size(575, 620);
        foreach (string target in pages) { Navigate(target); if (Controls.Cast<Control>().Any(c => !ClientRectangle.Contains(c.Bounds))) throw new Exception(target); }
    }
}