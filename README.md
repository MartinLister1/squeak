# Squeak

[![Build](https://github.com/MartinLister1/squeak/actions/workflows/build.yml/badge.svg)](https://github.com/MartinLister1/squeak/actions/workflows/build.yml)
[![MIT licence](https://img.shields.io/badge/licence-MIT-1a8a3c)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20and%2011-0078d4)

![Four toy like mice in green, amber, red and blue, each with a battery number on its back](docs/header.jpg)

See your Razer mouse battery percentage in the Windows system tray, next to the clock. No need to open Razer Synapse to check it.

The number sits inside a little mouse, and the colour tells you when to plug it in.

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/taskbar-light.gif">
  <img alt="Squeak on the Windows taskbar as the battery runs down from 82 to 9 percent, then charges to 100" src="docs/taskbar-dark.gif">
</picture>

It goes from green to amber to red, and blue while it charges:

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

A small lightning bolt means the cable is plugged in. At 100% it stays green with the bolt, because there is nothing left to charge.

It updates when you plug the cable in or out, and every 30 seconds the rest of the time. If the mouse is asleep it keeps the last number. With more than one Razer mouse, the icon shows the one with least left and the panel lists the rest.

After a day or two it also says roughly how long is left, such as "About 6 days left, 75 hours of use". Days go by how much you use the mouse. Hours count only the time it is awake. Both get better with time.

It gives one warning when the battery gets to 20%, and one message when a charge finishes. Right click the icon to change either:

1. **Warn me at** takes 10%, 15%, 20%, 30% or never. The red colour follows the level you pick.
2. **Tell me when it's full** turns the other message on or off.

## Which mice work

Squeak knows 41 kinds of Razer wireless mouse. One has been tried for real. The rest use a battery message that other open source projects have already documented, so they should work, but nobody has checked them with Squeak yet.

<details>
<summary><b>See the full list</b></summary>

| Mouse | Tried with Squeak? |
|---|---|
| Atheris ¹ | Not yet |
| Basilisk Mobile | Not yet |
| Basilisk Ultimate | Not yet |
| Basilisk V3 Pro | Not yet |
| Basilisk V3 Pro 35K | Not yet |
| Basilisk V3 Pro 35K Phantom Green | Not yet |
| Basilisk V3 X HyperSpeed ¹ | Not yet |
| Basilisk V4 Pro | Not yet |
| Basilisk X HyperSpeed ¹ | Not yet |
| Cobra HyperSpeed | Not yet |
| Cobra Pro | Not yet |
| DeathAdder V2 Pro | Not yet |
| DeathAdder V2 X HyperSpeed ¹ | Not yet |
| DeathAdder V3 HyperSpeed | Not yet |
| DeathAdder V3 Pro | Yes |
| DeathAdder V4 Pro | Not yet |
| HyperPolling dongle | Not yet |
| Lancehead | Not yet |
| Lancehead Wireless | Not yet |
| Mamba 2012 | Not yet |
| Mamba Chroma | Not yet |
| Mamba Wireless | Not yet |
| Naga Epic | Not yet |
| Naga Epic Chroma | Not yet |
| Naga Pro | Not yet |
| Naga V2 HyperSpeed ¹ | Not yet |
| Naga V2 Pro | Not yet |
| Naga V3 Pro | Not yet |
| Orochi V2 ¹ | Not yet |
| Ouroboros | Not yet |
| Pro Click | Not yet |
| Pro Click Mini ¹ | Not yet |
| Pro Click V2 | Not yet |
| Pro Click V2 Vertical | Not yet |
| Viper Mini SE | Not yet |
| Viper Ultimate | Not yet |
| Viper V2 Pro | Not yet |
| Viper V3 HyperSpeed ¹ | Not yet |
| Viper V3 Pro | Not yet |
| Viper V3 Pro SE | Not yet |
| Viper V4 Pro | Not yet |

¹ Takes AA batteries, so there is no charging colour.

</details>

If you have one of these, please [say whether it worked](https://github.com/MartinLister1/squeak/issues/new/choose). It takes a minute and helps the next person.

Squeak needs the USB receiver or the cable. It does not work over Bluetooth.

## Install

With winget, open a terminal and run:

```
winget install MartinLister.Squeak
```

Then press **Win + R**, type `squeak` and press Enter. New versions can take a few days to reach winget.

Or without winget:

1. Download `Squeak.exe` from the [Releases page](https://github.com/MartinLister1/squeak/releases/latest) and put it somewhere it can stay.
2. Open it. Windows may warn you, because the file is [not signed yet](CODE_SIGNING.md).

Either way, do this once it is open:

1. Click the up arrow by the clock and drag the icon onto the taskbar.
2. Right click the icon and pick **Start at login**.

To hear about new versions, right click the icon and turn on **Check for updates**. It is off unless you turn it on. Squeak then looks on GitHub once a day and tells you once when there is a new version. It never downloads or installs anything itself.

To update, click the version number in the menu to open the releases page. Exit Squeak, then replace the file. If you used winget, exit Squeak and run `winget upgrade MartinLister.Squeak`.

It needs Windows 10 or 11. You do not need Razer Synapse, and you do not need to install anything else.

To remove it, turn off **Start at login**, pick **Exit**, and delete the file, or run `winget uninstall MartinLister.Squeak`. Its settings are in the registry under `HKEY_CURRENT_USER\Software\Squeak`.

## Privacy

Squeak never goes online unless you turn on update checks. It asks the mouse for its battery level and whether it is charging, and nothing else.

With **Check for updates** on, it asks GitHub for the newest version number once a day. It sends nothing about you, your PC or your mouse. GitHub can see your IP address, as any website can.

## Code signing policy

Squeak is not signed yet. [The code signing policy](CODE_SIGNING.md) says who approves releases and how signing will work.

## Build it yourself

Run `build.cmd`. It uses the C# compiler that is already part of Windows. `tests\run.cmd` runs the tests. All of the code is in `src/Squeak.cs`.

## Help out

Bug reports and fixes are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) has the short version of how.

## Credits

The message format and most of the mouse ids come from the work of the [OpenRazer](https://github.com/openrazer/openrazer) project. The mouse list was checked against [razer-battery-report](https://github.com/xzeldon/razer-battery-report). The code here is written from scratch.

Squeak is not made, approved or supported by Razer. Razer and DeathAdder are trademarks of Razer Inc.

## Licence

[MIT](LICENSE). You can use, change and share it, as long as you keep the copyright notice.
