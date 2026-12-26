using System;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class WindowsStartup {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "CodexHelper";

    const string TrayArgument = "--tray";

    internal static bool IsTrayOnly(string[] args) {
        return Array.Exists(args, a => String.Equals(a, TrayArgument, StringComparison.OrdinalIgnoreCase));
    }

    static object ReadEntry() {
        using (var key = Registry.CurrentUser.OpenSubKey(RunKey)) {
            return key == null ? null :
                key.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        }
    }

    static void WriteEntry(string command) {
        if (command == null) {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true)) {
                if (key != null) key.DeleteValue(ValueName, false);
            }
        } else {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey)) {
                key.SetValue(ValueName, command, RegistryValueKind.String);
            }
        }
    }

    internal static void Attach(ContextMenuStrip menu, Action<string> warn) {
        AddStartupItem(menu, Application.ExecutablePath, ReadEntry, WriteEntry, warn);
    }

    // Tests exercise the menu with an in-memory entry, never the user's Run key.
    internal static ToolStripMenuItem AddStartupItem(ContextMenuStrip menu, string executable,
            Func<object> read, Action<string> write, Action<string> warn) {
        string widgetCommand = "\"" + executable + "\"";
        string trayCommand = widgetCommand + " " + TrayArgument;
        var item = new ToolStripMenuItem(Strings.Pick("Start with Windows", "Запускать вместе с Windows"));
        var off = new ToolStripMenuItem(Strings.Pick("Off", "Выключен"));
        var widget = new ToolStripMenuItem(Strings.Pick("Show widget", "Показать виджет"));
        var tray = new ToolStripMenuItem(Strings.Pick("Tray only", "Только в трее"));
        item.DropDownItems.AddRange(new ToolStripItem[] { off, widget, tray });
        menu.Items.Add(item);

        Action refresh = delegate {
            try {
                object entry = read();
                // The 1.1 startup command already launches the visible widget.
                off.Checked = entry == null;
                widget.Checked = String.Equals(entry as string, widgetCommand, StringComparison.OrdinalIgnoreCase);
                tray.Checked = String.Equals(entry as string, trayCommand, StringComparison.OrdinalIgnoreCase);
                item.Enabled = off.Checked || widget.Checked || tray.Checked;
                item.ToolTipText = item.Enabled ? "" : Strings.Pick(
                    "A different startup entry already uses this name.",
                    "Это имя уже занято другой записью автозагрузки.");
            } catch (Exception) {
                off.Checked = widget.Checked = tray.Checked = false;
                item.Enabled = false;
                item.ToolTipText = Strings.Pick("Cannot read startup settings.",
                    "Не удалось прочитать настройки автозагрузки.");
            }
        };
        menu.Opening += delegate { refresh(); };
        item.DropDownOpening += delegate { refresh(); };
        Action<ToolStripMenuItem,string> select = delegate(ToolStripMenuItem choice, string command) {
            refresh();
            if (!item.Enabled || choice.Checked) return;
            if (command != null && command.Length > 260) {
                warn(Strings.Pick("Move the app to a shorter path before enabling startup.",
                    "Для автозапуска переместите приложение в папку с более коротким путём."));
                return;
            }
            try {
                write(command);
            } catch (Exception) {
                refresh();
                warn(Strings.Pick("Cannot change startup settings.",
                    "Не удалось изменить настройки автозагрузки."));
                return;
            }
            refresh();
            if (!item.Enabled || !choice.Checked)
                warn(Strings.Pick("Could not verify startup settings.",
                    "Не удалось подтвердить изменение автозагрузки."));
        };
        off.Click += delegate { select(off, null); };
        widget.Click += delegate { select(widget, widgetCommand); };
        tray.Click += delegate { select(tray, trayCommand); };
        refresh();
        return item;
    }
}
