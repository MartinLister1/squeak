# Squeak

[![Build](https://github.com/MartinLister1/squeak/actions/workflows/build.yml/badge.svg)](https://github.com/MartinLister1/squeak/actions/workflows/build.yml)
[![MIT licence](https://img.shields.io/badge/licence-MIT-1a8a3c)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20and%2011-0078d4)

See your Razer mouse battery percentage in the Windows system tray, next to the clock. No need to open Razer Synapse to check it.

The number sits inside a little mouse, and the colour tells you when to plug it in.

![A mouse shaped icon with the battery number on it, in green, amber, red and blue](docs/colours.png)

| Colour | Meaning |
|---|---|
| Green | Above 40%, or fully charged |
| Amber | 21% to 40% |
| Red | 20% or less, plug it in |
| Blue | Charging |
| Grey | No reading, or no mouse found |

It updates when you plug the cable in or out, and every 30 seconds the rest of the time. If the mouse is asleep it keeps the last number. It gives one warning when the battery gets to 20%.

## Which mice work

| Mouse | Status |
|---|---|
| DeathAdder V3 Pro | Made for this one and tried with it |
| DeathAdder V2 Pro | Should work, not tried yet |
| Viper V2 Pro, Viper Mini SE | Should work, not tried yet |
| Basilisk V3 Pro, Basilisk Ultimate | Should work, not tried yet |
| Naga Pro | Should work, not tried yet |
| Cobra Pro | Should work, not tried yet |
| Pro Click | Should work, not tried yet |
| Lancehead Wireless, Mamba Wireless | Should work, not tried yet |
| Mice on the HyperPolling dongle | Should work, not tried yet |

"Should work" means OpenRazer documents the same battery message for that mouse. If you have one, please [say whether it worked](https://github.com/MartinLister1/squeak/issues/new/choose).

It does not work over Bluetooth, or with mice that take AA batteries, such as the HyperSpeed models and the Orochi V2.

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

The message format comes from the work of the [OpenRazer](https://github.com/openrazer/openrazer) project. The code here is written from scratch.

Squeak is not made, approved or supported by Razer. Razer and DeathAdder are trademarks of Razer Inc.

## Licence

[MIT](LICENSE). You can use, change and share it, as long as you keep the copyright notice.
