# Squeak

[![Build](https://github.com/MartinLister1/squeak/actions/workflows/build.yml/badge.svg)](https://github.com/MartinLister1/squeak/actions/workflows/build.yml)
[![MIT licence](https://img.shields.io/badge/licence-MIT-1a8a3c)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20and%2011-0078d4)

![Four toy like mice in green, amber, red and blue, each with a battery number on its back](docs/header.jpg)

See your Razer mouse battery percentage in the Windows system tray, next to the clock. No need to open Razer Synapse to check it.

The number sits inside a little mouse, and the colour tells you when to plug it in.

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/taskbar-light.png">
  <img alt="Squeak on the Windows taskbar at 82, 31 and 9 percent, and charging at 47 percent" src="docs/taskbar-dark.png">
</picture>

*The real app on Windows, with sample battery levels.*

| Colour | Meaning |
|---|---|
| Green | Above 40%, or fully charged |
| Amber | 21% to 40% |
| Red | 20% or less, plug it in |
| Blue | Charging |
| Grey | No reading, or no mouse found |

It updates when you plug the cable in or out, and every 30 seconds the rest of the time. If the mouse is asleep it keeps the last number. It gives one warning when the battery gets to 20%. Right click the icon and use **Warn me at** to pick 10%, 15%, 20%, 30% or never. The red colour follows the level you pick.

## Which mice work

Squeak knows 41 kinds of Razer wireless mouse. One has been tried for real. The rest use a battery message that other open source projects have already documented, so they should work, but nobody has checked them with Squeak yet.

<details>
<summary><b>See the full list</b></summary>

| Mouse | Tried with Squeak? |
|---|---|
| Atheris ¹ | Not tried yet |
| Basilisk Mobile | Not tried yet |
| Basilisk Ultimate | Not tried yet |
| Basilisk V3 Pro | Not tried yet |
| Basilisk V3 Pro 35K | Not tried yet |
| Basilisk V3 Pro 35K Phantom Green | Not tried yet |
| Basilisk V3 X HyperSpeed ¹ | Not tried yet |
| Basilisk V4 Pro | Not tried yet |
| Basilisk X HyperSpeed ¹ | Not tried yet |
| Cobra HyperSpeed | Not tried yet |
| Cobra Pro | Not tried yet |
| DeathAdder V2 Pro | Not tried yet |
| DeathAdder V2 X HyperSpeed ¹ | Not tried yet |
| DeathAdder V3 HyperSpeed | Not tried yet |
| DeathAdder V3 Pro | Tried, works |
| DeathAdder V4 Pro | Not tried yet |
| HyperPolling dongle | Not tried yet |
| Lancehead | Not tried yet |
| Lancehead Wireless | Not tried yet |
| Mamba 2012 | Not tried yet |
| Mamba Chroma | Not tried yet |
| Mamba Wireless | Not tried yet |
| Naga Epic | Not tried yet |
| Naga Epic Chroma | Not tried yet |
| Naga Pro | Not tried yet |
| Naga V2 HyperSpeed ¹ | Not tried yet |
| Naga V2 Pro | Not tried yet |
| Naga V3 Pro | Not tried yet |
| Orochi V2 ¹ | Not tried yet |
| Ouroboros | Not tried yet |
| Pro Click | Not tried yet |
| Pro Click Mini ¹ | Not tried yet |
| Pro Click V2 | Not tried yet |
| Pro Click V2 Vertical | Not tried yet |
| Viper Mini SE | Not tried yet |
| Viper Ultimate | Not tried yet |
| Viper V2 Pro | Not tried yet |
| Viper V3 HyperSpeed ¹ | Not tried yet |
| Viper V3 Pro | Not tried yet |
| Viper V3 Pro SE | Not tried yet |
| Viper V4 Pro | Not tried yet |

¹ Takes AA batteries, so there is no charging colour.

</details>

If you have one of these, please [say whether it worked](https://github.com/MartinLister1/squeak/issues/new/choose). It takes a minute and helps the next person.

Squeak needs the USB receiver or the cable. It does not work over Bluetooth.

## Install

1. Download `Squeak.exe` from the [Releases page](https://github.com/MartinLister1/squeak/releases/latest) and put it somewhere it can stay.
2. Open it. Windows may warn you, because the file is not signed.
3. Click the up arrow by the clock and drag the icon onto the taskbar.
4. Right click the icon and pick **Start at login**.

It needs Windows 10 or 11. You do not need Razer Synapse, and you do not need to install anything else.

To remove it, turn off **Start at login**, pick **Exit**, and delete the file. Its settings are in the registry under `HKEY_CURRENT_USER\Software\Squeak`.

## Privacy

Squeak never goes online. It asks the mouse for its battery level and whether it is charging, and nothing else.

## Build it yourself

Run `build.cmd`. It uses the C# compiler that is already part of Windows. `tests\run.cmd` runs the tests. All of the code is in `src/Squeak.cs`.

## Help out

Bug reports and fixes are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) has the short version of how.

## Credits

The message format and most of the mouse ids come from the work of the [OpenRazer](https://github.com/openrazer/openrazer) project. The mouse list was checked against [razer-battery-report](https://github.com/xzeldon/razer-battery-report). The code here is written from scratch.

Squeak is not made, approved or supported by Razer. Razer and DeathAdder are trademarks of Razer Inc.

## Licence

[MIT](LICENSE). You can use, change and share it, as long as you keep the copyright notice.
