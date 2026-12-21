# Keep Awake

A small, single-file Windows utility that stops your PC from sleeping or turning off the screen. It has presets, a custom timer, recurring schedules, a global hotkey, a tray icon and several color themes.

Written in C# (WinForms) with no dependencies beyond the .NET Framework that ships with Windows 10 and 11.

## Features

- **Presets and custom time:** start 30 min, 1 hr, 2 hr and so on with one click, or set any hours and minutes. Save custom times as new presets and give each preset its own color (right-click it).
- **Stay awake until I stop:** no time limit.
- **Progress bar and countdown:** the bar always shows and drains as time runs down. Press **+15 min** to extend a running timer.
- **Schedules:** up to 3 recurring windows (choose days, start time, length), for example weekdays 09:00 - 17:00. Overnight windows work.
- **Global hotkey:** default `Ctrl+Alt+K` starts or stops from anywhere. Change it in **Settings**.
- **Tray icon:** closing the window while active hides it in the tray. Right-click for quick presets and Exit.
- **Themes:** 10 built-in themes plus a custom accent color, with a dark title bar on Windows 10/11.
- **Option to let the screen turn off** while still keeping the PC awake.
- **Start with Windows** (hidden in the tray).
- **DPI aware** and animated.

## Build

You need Windows. The C# compiler that comes with Windows is enough.

```bat
build.bat
```

That compiles `KeepAwake.cs` into `KeepAwake.exe` using `csc.exe` from `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`. The code targets C# 5, so no extra tools are required.

You can also build with Mono on Linux or macOS:

```sh
mcs -target:winexe -out:KeepAwake.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll -win32icon:KeepAwake.ico KeepAwake.cs
```

The resulting exe only runs on Windows.

## Usage

Run `KeepAwake.exe`. To launch it from a shortcut, add an argument to the target:

| Argument | Effect |
| --- | --- |
| `90` | Start a 90 minute session, hidden in the tray |
| `inf` | Start with no time limit, hidden in the tray |
| `tray` | Start hidden in the tray without a session |

Example target: `"C:\Tools\KeepAwake\KeepAwake.exe" 90`

## Settings

Settings are stored in `%APPDATA%\KeepAwake\settings.txt`. The **About** tab has buttons to open that folder or reset everything to defaults.

`fontsize=` in that file controls the base font size (default 11.5).

## Notes

- Schedules only work while the app is running (including in the tray), so enable **Start with Windows** if you rely on them.
- The app uses the Windows `SetThreadExecutionState` API. Closing the app, or stopping the timer, restores normal sleep behavior immediately.
- The exe is not code-signed, so Windows SmartScreen may show an "unknown publisher" warning the first time.
- (made with the help of Claude)
