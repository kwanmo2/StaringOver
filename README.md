# StaringOver

StaringOver is a Windows focus dimmer inspired by [HazeOver](https://hazeover.com/). It keeps the active foreground window clear and dims the rest of the desktop with click-through overlay windows.

The app is built as a lightweight tray utility for Windows 10/11 using WPF and Win32 APIs.

## Features

- Keeps the active foreground window undimmed
- Dims inactive windows and background desktop areas
- Supports multiple monitors
- Click-through overlay, so mouse and keyboard input still go to the real windows
- System tray controls
- Configurable dimming intensity
- Dimming modes: Solid, Frosted Glass, Liquid Glass
- Configurable global toggle shortcut
- Fade animation with configurable duration
- Optional launch-at-login

## Requirements

- Windows 10 or Windows 11
- .NET 9 SDK for local development

The initial design targeted `.NET 10`, but this machine currently has the .NET 9 SDK installed. The project targets `net9.0-windows`; after installing the .NET 10 SDK, it can be upgraded by changing the target framework in `StaringOver.csproj` to `net10.0-windows`.

## Usage

Run the app and it will start in the system tray.

- Default shortcut: `Ctrl+Alt+D`
- Double-click the tray icon to open settings
- Right-click the tray icon to toggle dimming, choose preset dimming intensity, open settings, or exit

In the settings window you can adjust:

- Dimming enabled/disabled
- Dimming mode
- Dimming intensity
- Keyboard shortcut enabled/disabled
- Shortcut key combination
- Animation duration from `0.00 sec` to `1.00 sec`
- Launch at login

Shortcut capture behavior:

- Click the shortcut button, then press the desired key combination
- The shortcut must include at least one modifier key and one non-modifier key
- `Esc` cancels capture
- `Backspace` or `Delete` disables the shortcut
- If Windows reports that the shortcut is already in use, the app keeps running and shows the error in settings

## Settings

Settings are stored here:

```text
%AppData%\StaringOver\settings.json
```

Launch-at-login is registered through the current user's Windows Run key:

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

## Build

```powershell
dotnet build
```

## Publish

Create a self-contained Windows x64 build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

The published executable is written to:

```text
bin\Release\net9.0-windows\win-x64\publish\StaringOver.exe
```

If publish fails because `StaringOver.exe` is locked, exit the running tray app first and run the publish command again.

## Implementation Notes

- `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` tracks the active foreground window.
- `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` is used to get visible window bounds.
- WPF transparent topmost windows provide per-monitor dim overlays.
- Win32 extended window styles make overlays tool windows, non-activating, layered, and click-through.
- `RegisterHotKey` provides the global toggle shortcut.
- Frosted and liquid glass modes are simulated overlay materials. They do not capture or blur real background pixels.

## Known Limitations

- UAC secure desktop, lock screen, protected shell surfaces, and some exclusive fullscreen games cannot be reliably dimmed.
- Some apps may expose unusual window bounds or protected surfaces that do not behave like normal desktop windows.
- Multi-monitor and high-DPI setups are handled with per-monitor DPI awareness, but should still be visually checked on the target hardware.
