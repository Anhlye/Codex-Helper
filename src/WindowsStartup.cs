using System;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class WindowsStartup {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "CodexHelper";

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
        string command = "\"" + executable + "\"";
        var item = new ToolStripMenuItem(Strings.Pick("Start with Windows", "Запускать вместе с Windows"));
        menu.Items.Add(item);

        Action refresh = delegate {
            try {
                object entry = read();
                item.Checked = String.Equals(entry as string, command, StringComparison.OrdinalIgnoreCase);
                // Leave another installation or an unrelated command untouched.
                item.Enabled = entry == null || item.Checked;
                item.ToolTipText = item.Enabled ? "" : Strings.Pick(
                    "A different startup entry already uses this name.",
                    "Это имя уже занято другой записью автозагрузки.");
            } catch (Exception) {
                item.Checked = false;
                item.Enabled = false;
                item.ToolTipText = Strings.Pick("Cannot read startup settings.",
                    "Не удалось прочитать настройки автозагрузки.");
            }
        };
        menu.Opening += delegate { refresh(); };
        item.Click += delegate {
            bool enable = !item.Checked;
            refresh();
            if (!item.Enabled || item.Checked == enable) return;
            if (enable && command.Length > 260) {
                warn(Strings.Pick("Move the app to a shorter path before enabling startup.",
                    "Для автозапуска переместите приложение в папку с более коротким путём."));
                return;
            }
            try {
                write(enable ? command : null);
            } catch (Exception) {
                refresh();
                warn(Strings.Pick("Cannot change startup settings.",
                    "Не удалось изменить настройки автозагрузки."));
                return;
            }
            refresh();
            if (!item.Enabled || item.Checked != enable)
                warn(Strings.Pick("Could not verify startup settings.",
                    "Не удалось подтвердить изменение автозагрузки."));
        };
        refresh();
        return item;
    }
}
