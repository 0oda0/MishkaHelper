using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MishkaHelper.Core;

namespace MishkaHelper.Pages;

/// <summary>Wheel editor: Settings.Radial is the root ring in order (empty = default wheel).</summary>
public partial class RadialPage : UserControl
{
    static List<RadialEntry> R => Settings.Current.Radial;
    static Style S(string k) => (Style)Application.Current.Resources[k];

    readonly StackPanel _list = new();
    readonly TextBlock _count = UiKit.Text("", 12, true);
    readonly ComboBox _builtin = new() { Width = 260, Margin = new Thickness(0, 0, 8, 0) };

    public RadialPage()
    {
        InitializeComponent();
        Cards.Children.Add(ItemsCard());
        Cards.Children.Add(AddCard());
        Cards.Children.Add(_apps);
        Render();
        RenderApps();
    }

    /// <summary>The first edit turns the default wheel into an explicit list.</summary>
    static void Materialize()
    {
        if (R.Count > 0) return;
        foreach (var (key, icon, name) in RadialMenu.Catalog()) R.Add(new RadialEntry { Key = key, Label = name, Icon = icon });
    }

    static (string Icon, string Name) Look(RadialEntry e)
    {
        if (e.Key.StartsWith("act:")) return (e.Icon, e.Label);
        var b = RadialMenu.Catalog().FirstOrDefault(c => c.Key == e.Key);
        return b.Key == null ? (e.Icon, e.Label + " (недоступно)") : (b.Icon, b.Name);
    }

    void Changed() { Settings.Save(); Render(); }

    void Render()
    {
        _list.Children.Clear();
        var shown = R.Count > 0 ? R : RadialMenu.Catalog().Select(c => new RadialEntry { Key = c.Key, Label = c.Name, Icon = c.Icon }).ToList();
        for (int i = 0; i < shown.Count; i++)
        {
            int at = i;
            var (icon, name) = Look(shown[i]);
            var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            Button B(string glyph, string tip, Action act, bool enabled = true)
            {
                var b = new Button { Content = glyph, FontFamily = (FontFamily)FindResource("IconFont"), Style = S("GhostButton"), ToolTip = tip, IsEnabled = enabled };
                b.Click += (_, _) => { Materialize(); act(); Changed(); };
                btns.Children.Add(b);
                return b;
            }
            B("", "Выше", () => (R[at - 1], R[at]) = (R[at], R[at - 1]), at > 0);
            B("", "Ниже", () => (R[at + 1], R[at]) = (R[at], R[at + 1]), at < shown.Count - 1);
            B("", "Убрать из колеса", () => R.RemoveAt(at));
            DockPanel.SetDock(btns, Dock.Right);
            row.Children.Add(btns);
            var ic = UiKit.Icon(icon, 16); ic.Width = 30; ic.Foreground = (Brush)FindResource("AccentBrush");
            row.Children.Add(ic);
            row.Children.Add(new TextBlock { Text = $"{i + 1}. {name}", FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            _list.Children.Add(row);
        }
        _count.Text = shown.Count > RadialMenu.RootMax
            ? $"Пунктов: {shown.Count}. Больше {RadialMenu.RootMax} — остальные уйдут на страницу «Ещё →»."
            : $"Пунктов: {shown.Count} (удобно до {RadialMenu.RootMax}).";
        _builtin.Items.Clear();
        foreach (var c in RadialMenu.Catalog().Where(c => shown.All(s => s.Key != c.Key)))
            _builtin.Items.Add(new ComboBoxItem { Content = c.Name, Tag = c.Key });
        _builtin.IsEnabled = _builtin.Items.Count > 0;
        // An empty box looks broken — say why it's empty.
        if (_builtin.Items.Count == 0) _builtin.Items.Add(new ComboBoxItem { Content = "Все разделы уже в колесе", IsEnabled = false });
        _builtin.SelectedIndex = 0;
    }

    UIElement ItemsCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = "Пункты колеса", Style = S("H2") });
        sp.Children.Add(UiKit.Text("Первый — сверху, дальше по часовой стрелке.", 12, true));
        sp.Children.Add(new Border { Height = 6 });
        sp.Children.Add(_list);
        sp.Children.Add(_count);
        var wp = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        var test = new Button { Content = "Открыть колесо", Style = S("AccentButton") };
        test.Click += (_, _) => RadialMenu.Toggle();
        var reset = new Button { Content = "Вернуть как было" };
        reset.Click += (_, _) => { if (R.Count == 0 || UiKit.Confirm("Вернуть колесо по умолчанию? Твои пункты удалятся.")) { R.Clear(); Changed(); } };
        wp.Children.Add(test); wp.Children.Add(reset);
        sp.Children.Add(wp);
        return UiKit.Card(sp);
    }

    // ---------------- wheels for work programs ----------------
    readonly Border _apps = UiKit.Card(new StackPanel());
    string? _open;   // the set being edited

    void RenderApps()
    {
        var sp = (StackPanel)_apps.Child;
        sp.Children.Clear();
        sp.Children.Add(new TextBlock { Text = "Колёса с горячими клавишами", Style = S("H2") });
        var hint = UiKit.Text("Когда впереди Word, Excel, Photoshop или другая программа из списка, Ctrl+Alt+R открывает её быстрые клавиши. " +
            "Обычное колесо — первый пункт. Клавиши нажимаются в той программе, где ты был.", 12, true);
        hint.TextWrapping = TextWrapping.Wrap;
        sp.Children.Add(hint);
        var list = Settings.Current.AppWheels;
        void Save() { Settings.Save(); RenderApps(); }
        foreach (var aw in list.ToList())
        {
            var row = new DockPanel { Margin = new Thickness(0, 6, 0, 2) };
            var on = new CheckBox { Style = S("Switch"), IsChecked = aw.Enabled, VerticalAlignment = VerticalAlignment.Center };
            on.Click += (_, _) => { aw.Enabled = on.IsChecked == true; Settings.Save(); };
            var edit = new Button { Content = _open == aw.Name ? "Свернуть" : "Изменить", Margin = new Thickness(0, 0, 6, 0) };
            edit.Click += (_, _) => { _open = _open == aw.Name ? null : aw.Name; RenderApps(); };
            var del = new Button { Content = "\uE74D", FontFamily = (FontFamily)FindResource("IconFont"), Style = S("GhostButton"), ToolTip = "Удалить набор" };
            del.Click += (_, _) => { if (UiKit.Confirm($"Удалить колесо для «{aw.Name}»?")) { list.Remove(aw); Save(); } };
            var right = new StackPanel { Orientation = Orientation.Horizontal };
            right.Children.Add(edit); right.Children.Add(del); right.Children.Add(on);
            DockPanel.SetDock(right, Dock.Right);
            row.Children.Add(right);
            var title = new StackPanel();
            title.Children.Add(UiKit.Text(aw.Name, 14, weight: FontWeights.SemiBold));
            title.Children.Add(UiKit.Text($"{string.Join(", ", aw.Processes.Select(x => x + ".exe"))} · действий: {aw.Items.Count}", 11, true));
            row.Children.Add(title);
            sp.Children.Add(row);
            if (_open == aw.Name) sp.Children.Add(Editor(aw, Save));
        }
        var add = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        var neu = new Button { Content = "+ Выбрать приложение…", Style = S("AccentButton") };
        neu.Click += (_, _) => AddProgram(Save);
        var back = new Button { Content = "Вернуть готовые наборы" };
        back.Click += (_, _) =>
        {
            foreach (var p in AppWheels.Presets().Where(p => list.All(w => w.Name != p.Name))) list.Add(p);
            Save();
        };
        add.Children.Add(neu); add.Children.Add(back);
        sp.Children.Add(add);
    }

    internal static string ProcessKey(string value)
    {
        value = value.Trim();
        return value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? value[..^4].Trim() : value;
    }

    static string[] DiscoverExeNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var proc in System.Diagnostics.Process.GetProcesses())
        {
            using (proc)
            {
                try { if (proc.Id != Environment.ProcessId && proc.MainWindowHandle != IntPtr.Zero) names.Add(proc.ProcessName); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            }
        }
        foreach (var hive in new[] { Microsoft.Win32.RegistryHive.CurrentUser, Microsoft.Win32.RegistryHive.LocalMachine })
        foreach (var view in new[] { Microsoft.Win32.RegistryView.Registry64, Microsoft.Win32.RegistryView.Registry32 })
        {
            try
            {
                using var root = Microsoft.Win32.RegistryKey.OpenBaseKey(hive, view);
                using var apps = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths");
                if (apps == null) continue;
                foreach (var key in apps.GetSubKeyNames())
                    if (key.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) names.Add(ProcessKey(key));
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException) { }
        }
        return names.Where(s => s.Length > 0).OrderBy(s => s, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    internal static string[] FilterExeNames(IEnumerable<string> names, string input)
    {
        var query = ProcessKey(input);
        return names.Where(n => n.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(n => n + ".exe").ToArray();
    }

    void AddProgram(Action save)
    {
        var names = DiscoverExeNames();
        var input = new TextBox { Margin = new Thickness(0, 8, 0, 6), Padding = new Thickness(8, 5, 8, 5) };
        var results = new ListBox { Height = 156, Margin = new Thickness(0, 0, 0, 8) };
        var label = new TextBox { Margin = new Thickness(0, 4, 0, 4), Padding = new Thickness(8, 5, 8, 5) };
        var hint = UiKit.Text("", 12, true);
        hint.TextWrapping = TextWrapping.Wrap;
        var browse = new Button { Content = "Выбрать .exe…", Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Отмена", IsCancel = true, Margin = new Thickness(0, 0, 6, 0) };
        var add = new Button { Content = "Создать колесо", IsDefault = true, Style = S("AccentButton") };
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(UiKit.Text("Горячие клавиши для приложения", 16, weight: FontWeights.SemiBold));
        panel.Children.Add(UiKit.Text("Поиск по открытым и зарегистрированным EXE. Запускать приложение не нужно.", 12, true));
        panel.Children.Add(UiKit.WithHint(input, "Имя файла, например notepad.exe"));
        panel.Children.Add(results);
        panel.Children.Add(UiKit.WithHint(label, "Название колеса (необязательно)"));
        panel.Children.Add(hint);
        var row = new WrapPanel { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(browse); row.Children.Add(cancel); row.Children.Add(add); panel.Children.Add(row);
        var dialog = new Window
        {
            Owner = Window.GetWindow(this), Content = panel, Width = 530, SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, WindowStyle = WindowStyle.ToolWindow,
            Background = (Brush)Application.Current.Resources["CardBrush"], Foreground = (Brush)Application.Current.Resources["TextBrush"],
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Title = "Выбор приложения"
        };
        dialog.SourceInitialized += (_, _) => ThemeManager.ApplyBackdrop(dialog, false);
        void Filter()
        {
            results.ItemsSource = FilterExeNames(names, input.Text);
            hint.Text = results.Items.Count == 0 ? "Совпадений нет. Выбери файл или введи точное имя EXE." : "";
        }
        input.TextChanged += (_, _) => Filter();
        Filter();
        dialog.Loaded += (_, _) => input.Focus();
        browse.Click += (_, _) =>
        {
            var pick = new Microsoft.Win32.OpenFileDialog { Filter = "Приложения (*.exe)|*.exe", CheckFileExists = true };
            if (pick.ShowDialog(dialog) != true) return;
            input.Text = System.IO.Path.GetFileName(pick.FileName);
            results.SelectedItem = input.Text;
        };
        var list = Settings.Current.AppWheels;
        AppWheel? result = null;
        add.Click += (_, _) =>
        {
            var process = ProcessKey(results.SelectedItem as string ?? input.Text);
            if (process.Length == 0 || process is "." or ".." || process.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
            {
                hint.Text = "Выбери приложение или впиши имя файла без пути.";
                return;
            }
            result = list.FirstOrDefault(w => w.Processes.Contains(process, StringComparer.OrdinalIgnoreCase));
            if (result == null)
            {
                var name = label.Text.Trim();
                if (name.Length == 0) name = process;
                if (list.Any(w => string.Equals(w.Name, name, StringComparison.OrdinalIgnoreCase))) name += " (" + process + ")";
                result = new AppWheel { Name = name, Processes = { process } };
                list.Add(result);
            }
            dialog.DialogResult = true;
        };
        if (dialog.ShowDialog() != true || result == null) return;
        _open = result.Name;
        save();
    }

    UIElement Editor(AppWheel aw, Action save)
    {
        var sp = new StackPanel { Margin = new Thickness(16, 4, 0, 8) };
        for (int i = 0; i < aw.Items.Count; i++)
        {
            int at = i;
            var k = aw.Items[i];
            var row = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
            var btns = new StackPanel { Orientation = Orientation.Horizontal };
            Button B(string glyph, string tip, Action act, bool enabled = true)
            {
                var b = new Button { Content = glyph, FontFamily = (FontFamily)FindResource("IconFont"), Style = S("GhostButton"), ToolTip = tip, IsEnabled = enabled };
                b.Click += (_, _) => { act(); save(); };
                btns.Children.Add(b);
                return b;
            }
            B("\uE70E", "Выше", () => (aw.Items[at - 1], aw.Items[at]) = (aw.Items[at], aw.Items[at - 1]), at > 0);
            B("\uE70D", "Ниже", () => (aw.Items[at + 1], aw.Items[at]) = (aw.Items[at], aw.Items[at + 1]), at < aw.Items.Count - 1);
            B("\uE711", "Убрать", () => aw.Items.RemoveAt(at));
            DockPanel.SetDock(btns, Dock.Right);
            row.Children.Add(btns);
            var keys = UiKit.Text(k.Keys, 12, true); keys.Width = 150; keys.FontFamily = new FontFamily("Consolas"); keys.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(keys, Dock.Right);
            row.Children.Add(keys);
            row.Children.Add(new TextBlock { Text = $"{i + 1}. {k.Label}", FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(row);
        }
        var label = new TextBox { Width = 200, Margin = new Thickness(0, 6, 8, 0), Padding = new Thickness(8, 6, 8, 6) };
        var keysBox = new TextBox { Width = 170, Margin = new Thickness(0, 6, 8, 0), Padding = new Thickness(8, 6, 8, 6), FontFamily = new FontFamily("Consolas") };
        var rec = new Button { Content = "Записать", Margin = new Thickness(0, 6, 8, 0), ToolTip = "Нажми сочетание — оно впишется само" };
        rec.Click += (_, _) =>
        {
            rec.Content = "Жми…";
            KeyEventHandler? h = null;
            h = (_, e) =>
            {
                e.Handled = true;
                if (Hotkeys.Format(e, out string? _) is not { } combo) return;   // waiting for the main key
                keysBox.Text = AppWheels.FromHotkey(combo);
                keysBox.PreviewKeyDown -= h;
                rec.Content = "Записать";
            };
            keysBox.PreviewKeyDown += h;
            keysBox.Focus();
        };
        var add = new Button { Content = "+ Добавить", Margin = new Thickness(0, 6, 0, 0) };
        add.Click += (_, _) =>
        {
            var keys = keysBox.Text.Trim().ToLowerInvariant();
            if (label.Text.Trim().Length == 0 || !AppWheels.Valid(keys))
            {
                Osd.Show("\uE946", label.Text.Trim().Length == 0 ? "Подпиши действие" : "Не понимаю клавиши: пример ctrl+shift+n или alt w f f");
                return;
            }
            aw.Items.Add(new AppKey { Label = label.Text.Trim(), Keys = keys });
            save();
        };
        var addRow = new WrapPanel();
        addRow.Children.Add(UiKit.WithHint(label, "Подпись: «Новый слой»"));
        addRow.Children.Add(UiKit.WithHint(keysBox, "ctrl+shift+n"));
        addRow.Children.Add(rec); addRow.Children.Add(add);
        sp.Children.Add(addRow);
        sp.Children.Add(UiKit.Text("Несколько нажатий подряд — через пробел: «alt w f f» (буквы ленты Office). Клавиши: ctrl, alt, shift, win, буквы, цифры, f1–f24, enter, esc, [ ] ; = - и т. п.", 11, true));
        return sp;
    }

    UIElement AddCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = "Добавить", Style = S("H2") });

        sp.Children.Add(UiKit.Text("Встроенный раздел (с подменю)", 12, true));
        var row1 = new WrapPanel { Margin = new Thickness(0, 4, 0, 12) };
        var add1 = new Button { Content = "+ Добавить" };
        add1.Click += (_, _) =>
        {
            if (_builtin.SelectedItem is not ComboBoxItem { Tag: string key }) return;
            Materialize();
            R.Add(new RadialEntry { Key = key });
            Changed();
        };
        row1.Children.Add(_builtin); row1.Children.Add(add1);
        sp.Children.Add(row1);

        sp.Children.Add(UiKit.Text("Любое действие: функция, страница, профиль, программа, виджет, сценарий", 12, true));
        var (picker, selected, reset) = UiKit.ActionPicker();
        sp.Children.Add(picker);
        var label = new TextBox { Width = 220, Margin = new Thickness(0, 6, 8, 0), Padding = new Thickness(8, 6, 8, 6) };
        var add2 = new Button { Content = "+ Добавить в колесо", Margin = new Thickness(0, 6, 0, 0) };
        add2.Click += (_, _) =>
        {
            if (selected() is not { } cmd) { Osd.Show("", "Выбери действие в списке"); return; }
            // Short label by default: "Открыть: Защита" → "Защита".
            var name = label.Text.Trim();
            if (name.Length == 0) name = cmd.Name.Contains(": ") ? cmd.Name[(cmd.Name.IndexOf(": ") + 2)..] : cmd.Name;
            Materialize();
            R.Add(new RadialEntry { Key = "act:" + cmd.Action, Label = name.Length > 22 ? name[..21] + "…" : name, Icon = cmd.Icon });
            label.Text = ""; reset();
            Changed();
            Osd.Show("", $"«{name}» — в колесе, пункт {R.Count}");
        };
        var row2 = new WrapPanel();
        row2.Children.Add(UiKit.WithHint(label, "Подпись (необязательно)")); row2.Children.Add(add2);
        sp.Children.Add(row2);
        sp.Children.Add(UiKit.Text("Например: «Профиль: Игра» прямо в корне, «Открыть: Защита», «Виджет: Музыка», свой сценарий «Режим кино».", 11, true));
        return UiKit.Card(sp);
    }
}
