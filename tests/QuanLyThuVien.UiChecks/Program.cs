using System.ComponentModel;
using System.Reflection;
using QuanLyThuVien.Desktop.Forms;
using QuanLyThuVien.Desktop.Models;
using QuanLyThuVien.Desktop.UserControls;

namespace QuanLyThuVien.UiChecks;

internal static class Program
{
    private static int _failed;

    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        ApplicationConfiguration.Initialize();
        Check("Book selection and edit actions", () => CheckSelection(new SachControl(), "dgvSach", "txtMaSach", "MaSach", "txtTenSach", "Chỉnh sửa", "Ẩn sách"));
        Check("Reader selection and edit actions", () => CheckSelection(new DocGiaControl(), "dgvDocGia", "txtMaDocGia", "MaDocGia", "txtHoTen", "Lưu thay đổi", "Khóa / mở"));
        Check("Employee selection and edit actions", () => CheckSelection(new NhanVienControl("admin"), "dgvNhanVien", "txtMaNhanVien", "MaNV", "txtHoTen", "Lưu thay đổi", "Khóa / mở"));
        Check("Category and author selection", CheckCatalogSelection);
        Check("Loan/return selection", CheckLoanSelection);
        Check("Navigation preserves data, draft and filters; closes cached views", CheckNavigation);
        Check("Draft guards distinguish edits from loaded and read-only values", CheckDraftGuards);
        foreach (float scale in new[] { 1f, 1.25f, 1.5f })
            Check($"All screens remain accessible at scale {scale}", () => CheckLayouts(scale));
        if (args.Length == 2 && args[0] == "--screenshots")
            Check("Capture screens for visual review", () => CaptureScreenshots(args[1]));
        Console.WriteLine(_failed == 0 ? "All UI checks passed." : $"{_failed} UI check(s) failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(string name, Action test)
    {
        try { test(); Console.WriteLine($"PASS: {name}"); }
        catch (Exception ex) { _failed++; Console.WriteLine($"FAIL: {name}\n{ex}"); }
    }

    private static T Field<T>(object target, string name) =>
        (T)(target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(target) ?? throw new InvalidOperationException(name));

    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    private static void Prepare(Control control)
    {
        _ = control.Handle; // Create handles without showing a window.
        foreach (Control child in control.Controls) Prepare(child);
        control.PerformLayout();
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Click(Button button) => typeof(Button).GetMethod("OnClick",
        BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(button, new object[] { EventArgs.Empty });

    private static Button ButtonContaining(Control view, string text) =>
        Descendants(view).OfType<Button>().Single(b => b.Text.Contains(text));

    private static Button NavigationButton(Control view, string name) =>
        Descendants(view).OfType<Button>().Single(b => b.Name == name);

    private static void CaptureScreenshots(string directory)
    {
        Directory.CreateDirectory(directory);
        using (var login = new LoginForm())
        {
            login.Show();
            Prepare(login);
            Application.DoEvents();
            using var loginBitmap = new Bitmap(login.Width, login.Height);
            login.DrawToBitmap(loginBitmap, new Rectangle(Point.Empty, loginBitmap.Size));
            loginBitmap.Save(Path.Combine(directory, "Login.png"));
        }
        using var form = new MainForm(Roles.Admin, "admin");
        form.Show();
        Prepare(form);
        void CapturePage(string filename)
        {
            Prepare(form);
            Application.DoEvents();
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
            bitmap.Save(Path.Combine(directory, filename + ".png"));
        }
        foreach (var page in new[] { "Overview", "Books", "Catalog", "Readers", "Loans", "Staff", "Reports" })
        {
            Click(NavigationButton(form, "nav" + page));
            CapturePage(page);
            if (page == "Overview")
            {
                Click(ButtonContaining(form, "Mượn trả sách"));
                Assert(Field<Label>(form, "lblHeaderTitle").Text == "Mượn trả sách", "Dashboard loan shortcut did not navigate.");
                Click(NavigationButton(form, "navOverview"));
                Click(ButtonContaining(form, "Quản lý sách"));
                Assert(Field<Label>(form, "lblHeaderTitle").Text == "Quản lý sách", "Dashboard book shortcut did not navigate.");
                Click(NavigationButton(form, "navOverview"));
            }
            else if (page == "Books")
            {
                var view = Field<Dictionary<Type, UserControl>>(form, "_views")[typeof(SachControl)];
                var grid = Field<DataGridView>(view, "dgvSach");
                grid.CurrentCell = grid.Rows[0].Cells[0];
                Click(ButtonContaining(view, "Chỉnh sửa"));
                Assert(Field<TextBox>(view, "txtTenSach").Visible, "Book editor did not open.");
                CapturePage("BookEditor");
                Click(ButtonContaining(view, "Hủy"));
            }
            else if (page == "Loans")
            {
                var view = Field<Dictionary<Type, UserControl>>(form, "_views")[typeof(MuonTraControl)];
                var master = Field<DataGridView>(view, "dgvPhieuMuon");
                master.CurrentCell = master.Rows[0].Cells[0];
                var detail = Field<DataGridView>(view, "dgvChiTiet");
                detail.CurrentCell = detail.Rows[0].Cells[0];
                CapturePage("ReturnBook");
                var tabs = Descendants(view).OfType<TabControl>().Single();
                tabs.SelectedIndex = 1;
                CapturePage("CreateLoan");
                tabs.SelectedIndex = 0;
            }
        }
    }

    private static void CheckSelection(UserControl view, string gridName, string identityName,
        string keyColumn, string inputName, params string[] actionNames)
    {
        using (view)
        {
            view.Size = new Size(1100, 750);
            Prepare(view);
            var grid = Field<DataGridView>(view, gridName);
            var identity = Field<TextBox>(view, identityName);
            var input = Field<TextBox>(view, inputName);
            var actions = actionNames.Select(name => ButtonContaining(view, name)).ToArray();
            grid.CurrentCell = grid.Rows[0].Cells[0];
            grid.CurrentCell = grid.Rows[1].Cells[0]; // Same path as keyboard navigation.
            Assert(identity.Text == grid.CurrentRow!.Cells[keyColumn].Value?.ToString(), "Form points to a different row.");
            Assert(actions.All(b => b.Enabled), "Actions should be enabled for a selected row.");
            input.Text = "Unsaved draft";
            grid.CurrentCell = grid.CurrentRow.Cells.Cast<DataGridViewCell>().First(c => c.Visible && c.ColumnIndex != grid.CurrentCell!.ColumnIndex);
            Assert(input.Text == "Unsaved draft", "Moving within a row discarded the draft.");
            grid.Sort(grid.Columns[keyColumn]!, ListSortDirection.Descending);
            Assert(identity.Text == grid.CurrentRow!.Cells[keyColumn].Value?.ToString(), "Selection changed after sorting.");
            grid.CurrentCell = null;
            Assert(identity.Text.Length == 0 && actions.All(b => !b.Enabled), "Actions remain enabled without a selected row.");
        }
    }

    private static void CheckCatalogSelection()
    {
        using var view = new TacGiaTheLoaiControl { Size = new Size(1100, 750) };
        Prepare(view);
        foreach (var names in new[] { ("dgvTheLoai", "txtMaTheLoai", "MaTL"), ("dgvTacGia", "txtMaTacGia", "MaTG") })
        {
            var grid = Field<DataGridView>(view, names.Item1);
            var identity = Field<TextBox>(view, names.Item2);
            grid.CurrentCell = grid.Rows[0].Cells[0];
            grid.CurrentCell = grid.Rows[1].Cells[0];
            Assert(identity.Text == grid.CurrentRow!.Cells[names.Item3].Value?.ToString(), "Catalog form does not follow selection.");
            grid.CurrentCell = null;
            Assert(identity.Text.Length == 0, "Catalog identity remains selected.");
        }
    }

    private static void CheckLoanSelection()
    {
        using var view = new MuonTraControl("admin") { Size = new Size(1100, 750) };
        Prepare(view);
        var master = Field<DataGridView>(view, "dgvPhieuMuon");
        var detail = Field<DataGridView>(view, "dgvChiTiet");
        var label = Field<Label>(view, "lblSachDangChon");
        var confirm = Field<Button>(view, "btnXacNhanTra");
        var condition = Field<ComboBox>(view, "cboTinhTrangTra");
        master.CurrentCell = master.Rows[0].Cells[0];
        detail.CurrentCell = detail.Rows[0].Cells[0];
        Assert(confirm.Enabled && label.Text.Contains(detail.CurrentRow!.Cells["TenSach"].Value!.ToString()!), "Return selection is out of sync.");
        condition.SelectedIndex = 1;
        detail.CurrentCell = detail.Rows[1].Cells[0];
        Assert(!confirm.Enabled && !condition.Enabled, "Returned book can be returned again.");
        detail.CurrentCell = detail.Rows[0].Cells[0];
        Assert(confirm.Enabled && condition.SelectedIndex == 0, "Condition from previous book leaked into new selection.");
        detail.Sort(detail.Columns["TenSach"]!, ListSortDirection.Descending);
        Assert(label.Text.Contains(detail.CurrentRow!.Cells["TenSach"].Value!.ToString()!), "Return label does not match sorted selection.");
        master.CurrentCell = master.Rows[1].Cells[0];
        Assert(detail.Rows.Count == 1 && !confirm.Enabled, "Previous return selection survived a different loan.");
        master.CurrentCell = null;
        Assert(detail.Rows.Count == 0 && !confirm.Enabled, "Details remain active without a loan.");
        Field<TextBox>(view, "txtTimPhieu").Text = "no matching loan";
        Assert(!master.Rows.Cast<DataGridViewRow>().Any(r => r.Visible) && !confirm.Enabled, "Empty filter leaves return action enabled.");
    }

    private static void CheckNavigation()
    {
        var form = new MainForm(Roles.Admin, "admin");
        var cached = Field<Dictionary<Type, UserControl>>(form, "_views");
        try
        {
            Prepare(form);
            Click(NavigationButton(form, "navBooks"));
            var books = (SachControl)cached[typeof(SachControl)];
            var grid = Field<DataGridView>(books, "dgvSach");
            grid.Rows.Add("99", "9780000000000", "Added during this session", "Kỹ năng sống", "Dale Carnegie", "2026", "", "1", "1", "Hoạt động");
            int count = grid.Rows.Count;
            Field<TextBox>(books, "txtTimKiem").Text = "Clean";
            Field<TextBox>(books, "txtTenSach").Text = "Draft book title";
            Click(NavigationButton(form, "navReaders"));
            Click(NavigationButton(form, "navBooks"));
            Assert(ReferenceEquals(books, cached[typeof(SachControl)]), "Navigation recreated the screen.");
            Assert(grid.Rows.Count == count, "Session data was discarded.");
            Assert(Field<TextBox>(books, "txtTenSach").Text == "Draft book title", "Draft was discarded.");
            Assert(Field<TextBox>(books, "txtTimKiem").Text == "Clean", "Filter was discarded.");
            Click(NavigationButton(form, "navBooks"));
            Assert(Field<TextBox>(books, "txtTenSach").Text == "Draft book title", "Clicking the active menu discarded the draft.");
            foreach (var menu in new[] { "navCatalog", "navLoans", "navStaff", "navReports" })
                Click(NavigationButton(form, menu));
            Assert(cached.Count == 7, "Unexpected screen cache count.");
        }
        finally { form.Dispose(); }
        Assert(cached.Values.All(v => v.IsDisposed), "Cached screens were not disposed with MainForm.");

        using var librarian = new MainForm(Roles.ThuThu, "thuthu01");
        Click(NavigationButton(librarian, "navStaff"));
        Assert(!Field<Dictionary<Type, UserControl>>(librarian, "_views").ContainsKey(typeof(NhanVienControl)), "Employee screen bypassed role check.");
    }

    private static void CheckDraftGuards()
    {
        foreach (var item in new (UserControl View, string Guard, string Name, string Identity, string Grid)[]
        {
            (new SachControl(), "_draftGuard", "txtTenSach", "txtMaSach", "dgvSach"),
            (new DocGiaControl(), "_draftGuard", "txtHoTen", "txtMaDocGia", "dgvDocGia"),
            (new NhanVienControl("admin"), "_draftGuard", "txtHoTen", "txtMaNhanVien", "dgvNhanVien"),
            (new TacGiaTheLoaiControl(), "_categoryDraft", "txtTenTheLoai", "txtMaTheLoai", "dgvTheLoai"),
            (new TacGiaTheLoaiControl(), "_authorDraft", "txtTenTacGia", "txtMaTacGia", "dgvTacGia")
        })
        {
            using var view = item.View;
            Prepare(view);
            var guard = Field<object>(view, item.Guard);
            bool IsDirty() => (bool)guard.GetType().GetProperty("IsDirty")!.GetValue(guard)!;
            Assert(!IsDirty(), "Loading records created a false unsaved-change warning.");
            Field<TextBox>(view, item.Identity).Text = "Read-only identity changed";
            Assert(!IsDirty(), "Read-only identity should not mark the editor dirty.");
            Field<TextBox>(view, item.Name).Text = "Unsaved user input";
            Assert(IsDirty(), "Editing input was not detected.");
            var grid = Field<DataGridView>(view, item.Grid);
            grid.CurrentCell = grid.Rows[0].Cells[0];
            grid.CurrentCell = grid.Rows[1].Cells[0];
            Assert(!IsDirty(), "Loading another record did not reset the saved baseline.");
            // Exercise both user decisions through the actual reset/cancel button without opening a modal dialog.
            bool discard = false;
            var editor = Field<TextBox>(view, item.Name).Parent!;
            var decisionGuard = Activator.CreateInstance(guard.GetType(), new object?[] { editor, null, new Func<bool>(() => discard) })!;
            view.GetType().GetField(item.Guard, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(view, decisionGuard);
            var reset = Descendants(editor).OfType<Button>().Single(b => b.Text == (view is SachControl ? "Hủy" : "Nhập mới"));
            var name = Field<TextBox>(view, item.Name);
            name.Text = "Keep this unsaved input";
            Click(reset);
            Assert(name.Text == "Keep this unsaved input", "Declining discard lost user input.");
            discard = true;
            Click(reset);
            Assert(name.Text == "", "Accepting discard did not clear the editor.");
            Assert(!(bool)decisionGuard.GetType().GetProperty("IsDirty")!.GetValue(decisionGuard)!, "Reset left a false unsaved-change warning.");
        }
    }

    private static void CheckLayouts(float scale)
    {
        Func<UserControl>[] factories = [() => new DashboardControl(), () => new SachControl(),
            () => new DocGiaControl(), () => new NhanVienControl("admin"),
            () => new TacGiaTheLoaiControl(), () => new MuonTraControl("admin"), () => new BaoCaoControl()];
        foreach (var factory in factories)
        {
            using var view = factory();
            view.Size = new Size(730, 500);
            Prepare(view);
            if (scale != 1) view.Scale(new SizeF(scale, scale));
            view.Size = new Size(730, 500);
            view.PerformLayout();
            var viewport = (Panel)view.Controls["ViewViewport"]!;
            var content = (Panel)viewport.Controls["ViewContent"]!;
            Assert(content.Width >= content.MinimumSize.Width && content.Height >= content.MinimumSize.Height, $"{view.GetType().Name}: content shrank below minimum.");
            Assert(viewport.HorizontalScroll.Visible == (content.Width > viewport.ClientSize.Width)
                && viewport.VerticalScroll.Visible == (content.Height > viewport.ClientSize.Height),
                $"{view.GetType().Name}: missing scrollbars for overflowing content.");
            foreach (var control in Descendants(content).Where(c => c is Button or TextBox or ComboBox or DateTimePicker or NumericUpDown or CheckedListBox or DataGridView))
            {
                var parent = control.Parent!;
                Assert(control.Left >= 0 && control.Top >= 0 && control.Right <= parent.ClientSize.Width + 1 && control.Bottom <= parent.ClientSize.Height + 1,
                    $"{view.GetType().Name}: clipped {control.GetType().Name} '{control.Text}' {control.Bounds} in {parent.ClientSize}.");
            }
            view.Size = new Size(1800, 1200);
            view.PerformLayout();
            Assert(content.Size == viewport.ClientSize, $"{view.GetType().Name}: content does not fill a larger window.");
        }
    }
}
