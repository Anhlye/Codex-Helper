<div align="center">

<img src="docs/logo.png" width="112" alt="Codex Helper">

# Codex Helper

**Your remaining Codex limits in a tiny Windows widget.**

[Download for Windows x64](https://github.com/Anhlye/Codex-Helper/releases/latest/download/CodexHelper-windows-x64.zip) &nbsp; · &nbsp; [Русский](README.ru.md) &nbsp; · &nbsp; [Releases](https://github.com/Anhlye/Codex-Helper/releases)

<img src="docs/mini-en-US.png" alt="5 hours, 23% left. 7 days, 72% left." width="120"> &nbsp; <img src="docs/mini-en-US-weekly.png" alt="Weekly limit only, 72% left." width="78">

<sub>Two limits or just one. Examples use simulated data.</sub>

</div>

Codex Helper sits above your windows and shows how much you have **left**. It follows the limits reported by Codex. If your account reports only a weekly window, the widget shrinks to fit. Hover to see local reset times. Click for details.

## Get started

1. Use Windows 10 or 11 x64 with .NET Framework 4.8. Install [Codex CLI](https://github.com/openai/codex) and sign in with an account that reports usage limits.
2. Download the **Windows x64 ZIP** above, extract it and run **CodexHelper.exe** as a regular user. The build is unsigned. The release includes SHA-256 checksums.
3. If the widget shows an error, right-click it and select **Choose codex.exe…**. Pick the trusted native executable from your Codex installation. A `.cmd` or `.ps1` wrapper will not work.

No installer, admin rights, Windhawk or VPN required. The app follows your Windows display language, with English as the fallback and Russian available.

## Everyday use

| Gesture | Result |
| --- | --- |
| Drag the strip | Move it. The position is saved for the next launch. |
| Hover | See the remaining percentages and local reset times. |
| Click | Open the detailed view below. Close it to return to the strip. |
| Right-click the strip or tray icon | Refresh, unpin, hide the strip, set startup, configure Happ or quit. |
| Click the tray icon | Bring back the strip. |

Green means more than 30% remains, yellow means 11–30% and red means 10% or less. At 100% display scaling the strip measures 120 × 34 pixels with both limits and 78 × 34 with one.

<details>
<summary>Detailed view with sample values</summary>

![Details with two reset times](docs/widget-en-US.png)

</details>

## Start with Windows

Right-click the widget or tray icon and open **Start with Windows**. A checkmark shows the selected mode.

- **Off** (default) — Codex Helper stays closed at sign-in.
- **Show widget** — the compact widget and the tray icon appear together.
- **Tray only** — limits update in the background. Click the tray icon to show the widget.

Your choice takes effect at your next Windows sign-in and leaves the current view unchanged. If startup was enabled in 1.1, **Show widget** stays selected.

Choose **Off** before moving or removing the executable. After moving it, select your preferred mode from the new folder. If Windows blocks the launch, check Startup Apps in Windows Settings.

## Optional integrations

- **Happ** is off by default. With Happ installed in its standard Program Files folder and a server selected, enable **Auto-connect Happ for ChatGPT**. The helper checks when the supported packaged ChatGPT desktop app comes to the foreground and requests a connection if needed. This can happen after the app opens. Closing ChatGPT does not disconnect Happ. A green dot indicates a local tunnel or proxy signal, not proof that any specific traffic uses the VPN.
- **Windhawk** users can also display limits in [this edition of Mac Island & Dock](windhawk/README.md). It is separate from the floating widget. Use `CodexHelper.exe --tray` for tray-only startup. Use `CodexHelper.exe --stop` to quit a running copy.

## Data and troubleshooting

The helper starts `codex.exe app-server` over standard input/output and requests `account/rateLimits/read` about every 30 seconds. Codex handles authentication and may contact OpenAI. The helper does not read login files, record prompts or upload usage to a separate service. It supports 300- and 10,080-minute windows. A missing limit is omitted. Expired or invalid responses trigger a retry instead of displaying invented values.

- **No data** — check your Codex sign-in, connection and CLI version. Some accounts or API-key sessions may not expose these windows. Restart after switching accounts.
- **CLI discovery** — `CODEX_HELPER_CLI` takes precedence over the path selected in the menu, then the per-user Codex installation and `PATH`. Set it to a full local path to `codex.exe`.
- **Local files** — `%LOCALAPPDATA%\CodexHelper` contains the last successful `codex-usage.json` with usage, reset times and a local icon path, plus the icon and any saved preferences. A stale export can survive a network error. Use **Open data folder** to inspect it. To uninstall, quit, then remove the extracted files and this folder.
- **Report an issue** — include the app version, Windows version and what you expected. Keep local paths, account details and authentication files private.

## Build and contribute

Run `.\build.ps1 -Preview` from the repository root in PowerShell on Windows x64. The script uses the .NET Framework C# compiler, builds `dist\CodexHelper.exe` and runs offline tests. The optional `-Preview` switch also renders both layouts with simulated data. No API key, account or VPN is needed for tests. See [Windhawk instructions](windhawk/README.md) for the separate C++ build.

Made by [Anhlye](https://github.com/Anhlye). Independent community project, unaffiliated with OpenAI, Windhawk or Happ. The optional mod builds on [Mac Island & Dock by caliberda](https://windhawk.net/mods/mac-island-dock) and retains the original credits, including m417z. Released under [GPL-3.0-only](LICENSE).
