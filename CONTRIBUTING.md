# Contributing

## Report a fault

Open an issue. Right click the Squeak icon, pick **Copy details for a bug report**, and paste the result in. It lists the Windows version, the ids of connected input devices, and the last reading. It has no names or serial numbers.

## Add a mouse

1. Find the USB id in the [OpenRazer](https://github.com/openrazer/openrazer) source.
2. Find the transaction id OpenRazer uses when it reads the charge level.
3. Add a line to the `Models` list in `src/Squeak.cs`. The transaction id is `0x1F` unless you give another.
4. Try it with the real mouse, both on the cable and on the receiver.

Please only add a mouse you have tested.

## Change the code

1. Keep it to C# 5, so `build.cmd` works on any Windows PC with nothing installed.
2. Run `tests\run.cmd` and add a test if you change how readings are worked out.
3. Keep each pull request to one change, and say how you checked it.

Squeak is meant to stay small. It shows one number clearly and never goes online unless the person turns on update checks.
