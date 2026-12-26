# Mac Island & Dock · Codex Helper edition

[Standalone app](../README.md) · [Русская инструкция](#подключение)

The optional Windhawk mod is a fork of [Mac Island & Dock 3.5.0 by caliberda](https://github.com/ramensoftware/windhawk-mods/blob/main/mods/mac-island-dock.wh.cpp), including taskbar XAML work by [m417z](https://github.com/m417z). The fork adds remaining percentages, per-limit reset tips, a ChatGPT button with optional Happ confirmation, media tips and click handling. These additions use Russian tooltip text. The full mod also changes desktop and taskbar behavior. For just the floating widget, use the EXE alone.

1. Start Codex Helper and wait for the first successful refresh. Open its data folder from the tray.
2. Back up your existing Windhawk settings. Disable the original Mac Island & Dock before enabling this fork. In Windhawk, create a new local mod and replace the template with the entire [source file](mac-island-dock.wh.cpp) from the downloaded release. Compile it in Windhawk. Keep the helper running.
3. In the island settings, enable **Apps and tools → AI usage → Custom (JSON file)** and choose `%LOCALAPPDATA%\CodexHelper\codex-usage.json`. Use **Both** for both available limits. Disable duplicate built-in Codex entries if necessary.
4. Hover over a percentage to see the reset time. The icon opens the supported Store ChatGPT package. With Happ auto-connect enabled, the button waits for a local connection signal before opening ChatGPT. With it disabled, the button opens ChatGPT directly. The helper must be running in either case.
5. To revert, disable the local mod and re-enable the original. Local mods have independent settings. Avoid running both at once.

## Подключение

Для отдельного виджета достаточно EXE. Мод дополнительно меняет панель задач и оформление рабочего стола. В основе — Mac Island & Dock 3.5.0 от caliberda, включая код m417z. В этой версии добавлены проценты остатка, подсказки о сбросе, кнопка ChatGPT с проверкой Happ и подсказки плеера.

1. Запустите Codex Helper, дождитесь появления процентов и выберите «Открыть папку данных» в меню.
2. Сохраните настройки Windhawk и отключите исходный Mac Island & Dock. Создайте локальный мод, замените содержимое редактора полным текстом [файла мода](mac-island-dock.wh.cpp) из выпуска и скомпилируйте его в Windhawk.
3. В настройках острова откройте раздел приложений и инструментов, включите «Использование ИИ», выберите пользовательский JSON и укажите `%LOCALAPPDATA%\CodexHelper\codex-usage.json`. Выберите показ обоих лимитов. Если значения дублируются, отключите встроенный источник Codex.
4. Наведите курсор на процент для просмотра времени сброса. При включённой интеграции кнопка ChatGPT ждёт подтверждения Happ, при выключенной открывает ChatGPT сразу. Для кнопки требуется работающее приложение Codex Helper и поддерживаемый пакет ChatGPT из Microsoft Store.
5. Чтобы вернуться к прежнему виду, отключите локальный мод и включите исходный. Не включайте оба одновременно.

## Developer checks

The optional build uses Node.js and the compiler shipped with Windhawk. Supply its installation directory and engine version. The commands compile into `dist` without installing DLLs or editing the registry. The tests use synthetic values and a stub for app launch.

```powershell
$wh = Join-Path $env:ProgramFiles 'Windhawk'
node windhawk/build.cjs $wh 1.7.3
.\tests\test-tips.ps1 -Windhawk $wh
.\tests\test-click.ps1 -Windhawk $wh
```

The local IPC bridge uses the caption `CodexHelper.Happ.7E1C6C40.v1`. This fork and the matching helper are intended to be used together. Both are [GPL-3.0-only](../LICENSE).
