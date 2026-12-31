# Code signing policy

**Squeak is not signed yet.** The plan is to ask SignPath Foundation, which signs open source projects for free. This page says how signing will work if they accept.

Once that is in place: free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## What gets signed

Only `Squeak.exe`, built by [GitHub Actions](https://github.com/MartinLister1/squeak/actions/workflows/build.yml) from the code in this repository. It has no other parts and uses no outside libraries, only what comes with Windows. The product name is always Squeak, and the version matches the release.

## Who does what

| Role | Who |
|---|---|
| Author | [Martin Lister](https://github.com/MartinLister1) |
| Reviewer, for changes sent in by other people | [Martin Lister](https://github.com/MartinLister1) |
| Approver, for each release that is signed | [Martin Lister](https://github.com/MartinLister1) |

Each release is approved by hand before it is signed.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

Squeak never goes online unless you turn on **Check for updates**, which is off to begin with. It then asks GitHub for the newest version number once a day, and sends nothing about you, your PC or your mouse. GitHub can see your IP address, as any website can. Turn it off in the same menu.

## What it changes on your PC

1. Its settings go in the registry under `HKEY_CURRENT_USER\Software\Squeak`.
2. It starts with Windows only if you turn on **Start at login**.

[How to remove it](README.md#install) is in the readme.

## Check a download

Each release has a `Squeak.exe.sha256` file. Run `Get-FileHash Squeak.exe` in PowerShell and compare the two.

If a signed copy of Squeak does something it should not, please [open an issue](https://github.com/MartinLister1/squeak/issues/new/choose).
