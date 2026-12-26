# CpuReduct

A lightweight Windows tray utility that caps CPU speed **and** cleans
memory, in the style of Mem Reduct. One small exe, no installer,
settings kept in a portable `CpuReduct.ini` next to the exe.

## Download

Get `CpuReduct.exe` from the [Releases](../../releases) page and run it.
It lives in the system tray; right-click the tray icon for the menu,
double-click to open the window. Closing the window minimizes to tray —
use **Restore 100% and Exit** in the tray menu to quit.

## CPU cap

- Caps *Maximum processor state* (`PROCTHROTTLEMAX`) via `powercfg`,
  separately for plugged-in (AC) and battery (DC). Default cap: **70%**.
- Presets 50 / 70 / 85 / 100% and a 30–100% slider.
- CPU % uses `% Processor Time`, so it matches Task Manager.
- Auto reduction: while usage stays above your threshold the cap steps
  down, but **never below the cap you chose**; it steps back up when the
  CPU cools down. Interval auto-reduction is available and **off by
  default**.
- Optional "disable turbo/boost" (99% even at a 100% cap).
- Hotkey **Ctrl+Alt+C** (or R) toggles 70% / 100%.

## Memory cleaning

- Live RAM % in the window and (optionally) in the tray icon, with
  physical and virtual (page file) totals, used and free.
- **Clean Memory** button, tray menu item, and hotkey **Ctrl+Alt+M**.
- Choose what to clean: process working sets, system file cache,
  modified page list, standby list. Working sets and file cache are on
  by default; modified/standby are off and need administrator rights —
  without them those areas are skipped safely and the result says so.
- Auto clean when RAM reaches a threshold (default 90%, 5-minute
  cooldown) and/or on an interval (off by default). Both can be disabled.
- A notification shows how much was freed and the new RAM %; every clean
  can be written to `CpuReduct.log` next to the exe.

> Note: cleaning frees cached RAM, but apps may have to reload data
> afterwards and can feel slower for a moment. That is normal for every
> memory cleaner.

## Extras

- Top processes list with per-process **CPU %** and memory (MB).
- 60-second history graph: CPU (green) and RAM (blue), with the auto
  threshold line.
- Per-process limit list: named processes run at Below Normal priority.
  A "never touch" exclusion list protects processes from both limiting
  and working-set trimming.
- Tray icon can show CPU %, RAM %, or whichever is higher; warning /
  danger levels and colors, opacity, border, rounded icon, and
  single/double/middle click actions are configurable.
- Start with Windows, start minimized, always on top, dark theme,
  font size, English/Bangla UI, confirm prompts, notifications.
- Command line: `-cap70` (30–100), `-reduce` (one step down, then exit),
  `-restore` (back to 100%, then exit).

CPU temperature is intentionally not shown: without a kernel driver the
readings available to a normal app are unreliable.

## Build from source

The app is a single C# WinForms file (`CpuReduct/CpuReduct.cs`).
On Windows, run `CpuReduct/Build-Exe.bat` (uses the built-in .NET
Framework `csc.exe`, no downloads), or let GitHub Actions build it
(see `.github/workflows/build.yml`).

## Notes

- No passwords or personal data are stored. `CpuReduct.ini` and
  `CpuReduct.log` stay next to the exe on your own PC.
- The exe is unsigned, so Windows SmartScreen may warn on first run.
