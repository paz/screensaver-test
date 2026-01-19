# YourSaver (.NET 10 WPF Screensaver)

A Windows screensaver built with .NET 10 and WPF that can render videos/images via libmpv and HTML via WebView2.

## Solution structure

- **Saver.App**: WPF screensaver host, mode parsing, windows, configuration UI.
- **Saver.Core**: Models, settings load/save/validation, logging, asset scheduling.
- **Saver.Hosts**: mpv and WebView2 hosts, shared WebView2 environment, asset player.

## Build

```bash
dotnet build Saver.sln
```

## Run modes

Windows screensavers are launched by the OS with specific arguments. You can simulate them from the command line:

```bash
# Run fullscreen on all monitors
yourSaver.scr /s

# Show configuration UI
yourSaver.scr /c

# Preview mode (HWND provided by Windows)
yourSaver.scr /p <HWND>
```

## Install as a screensaver

1. Build the project to produce `Saver.App.exe`.
2. Rename it to `YourSaver.scr`.
3. Copy it to `%WINDIR%\System32` or another folder.
4. In Windows **Personalization → Lock screen → Screen saver settings**, select `YourSaver`.

## Settings

The app reads/writes settings here:

- `%AppData%\YourSaver\settings.json`

WebView2 user data is stored here:

- `%LocalAppData%\YourSaver\WebView2\`

Logs are written to:

- `%LocalAppData%\YourSaver\Logs\`

A default `settings.json` is included at the repo root as a template.

## Behavior summary

- **/s**: One borderless fullscreen window per monitor, exits on key press, mouse click, or significant mouse move.
- **/p**: Child window inside preview HWND, shows the first asset only, muted, strict WebView2 security.
- **/c**: Minimal configuration UI to add/remove/reorder assets and edit playback/security options.

## Dependencies

- libmpv (`mpv-1.dll`) must be available on PATH for video/image playback.
- WebView2 Runtime is required for HTML assets.
