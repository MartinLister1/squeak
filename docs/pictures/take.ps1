# Takes the taskbar pictures and records the GIF for the readme, in dark and light.
# Meant for a throwaway Windows machine: it changes the theme and restarts Explorer.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /langversion:5 /target:winexe /main:Squeak.Demo /out:SqueakDemo.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Squeak.cs docs\pictures\Demo.cs
if ($LASTEXITCODE -ne 0) { throw 'The demo did not build' }

$levels = @(@('OnBattery', 82), @('OnBattery', 31), @('OnBattery', 9), @('Charging', 47))

function Start-Demo($state, $percent) { $p = Start-Process .\SqueakDemo.exe -ArgumentList $state, $percent -PassThru; Start-Sleep 5; $p }

function Set-Theme($light) {
    $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
    if (-not (Test-Path $key)) { New-Item $key -Force | Out-Null }
    Set-ItemProperty $key AppsUseLightTheme $light -Type DWord
    Set-ItemProperty $key SystemUsesLightTheme $light -Type DWord
    Stop-Process -Name explorer -Force
    Start-Sleep 6
    if (-not (Get-Process explorer -ErrorAction SilentlyContinue)) { Start-Process explorer; Start-Sleep 5 }
    (New-Object -ComObject Shell.Application).MinimizeAll()
    Start-Sleep 2
}

# UK date and time on the taskbar clock. Explorer picks it up when it restarts.
Set-Culture en-GB
Set-TimeZone -Id 'GMT Standard Time'

# Windows only offers to keep an icon on the taskbar once it has seen it.
$p = Start-Demo OnBattery 82
Stop-Process -Id $p.Id
Get-ChildItem 'HKCU:\Control Panel\NotifyIconSettings' | ForEach-Object {
    if ((Get-ItemProperty $_.PSPath).ExecutablePath -like '*SqueakDemo*') { Set-ItemProperty $_.PSPath IsPromoted 1 -Type DWord }
}

foreach ($theme in 'dark', 'light') {
    Set-Theme ([int]($theme -eq 'light'))
    $sheet = New-Object Drawing.Bitmap 620, 460
    $draw = [Drawing.Graphics]::FromImage($sheet)
    for ($i = 0; $i -lt 4; $i++) {
        $p = Start-Demo $levels[$i][0] $levels[$i][1]
        $screen = [Windows.Forms.Screen]::PrimaryScreen.Bounds
        $shot = New-Object Drawing.Bitmap 300, 220
        $g = [Drawing.Graphics]::FromImage($shot)
        $g.CopyFromScreen($screen.Right - 300, $screen.Bottom - 220, 0, 0, $shot.Size)
        $draw.DrawImage($shot, ($i % 2) * 320, [Math]::Floor($i / 2) * 240, 300, 220)
        $g.Dispose(); $shot.Dispose()
        Stop-Process -Id $p.Id
        Start-Sleep 1
    }
    $draw.Dispose()
    $sheet.Save("$pwd\docs\taskbar-$theme.png", [Drawing.Imaging.ImageFormat]::Png)

    $p = Start-Process .\SqueakDemo.exe -ArgumentList 'Tour', "$env:TEMP\tour-$theme" -PassThru
    if (-not $p.WaitForExit(90000)) { $p.Kill(); throw 'The recording did not finish' }
    python docs\pictures\gif.py "$env:TEMP\tour-$theme" "docs\taskbar-$theme.gif"
    if ($LASTEXITCODE -ne 0) { throw 'The GIF was not made' }
}
