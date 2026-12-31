# Runs the real app to check the update check. Meant for a throwaway Windows
# machine, because it changes Squeak's settings.
$ErrorActionPreference = 'Stop'
$key = 'HKCU:\Software\Squeak'
function Read-Setting($name) { (Get-ItemProperty $key -ErrorAction SilentlyContinue).$name }
function Invoke-Squeak($exe) { $p = Start-Process $exe -ArgumentList '--quiet' -PassThru; Start-Sleep 45; Stop-Process -Id $p.Id }

# Off, as it is for everyone at first.
Invoke-Squeak .\Squeak.exe
if (Read-Setting LastUpdateCheck) { throw 'It looked for updates without being asked' }
'Off: did not look'

# On, in a copy that thinks it is version 1.0.0.
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
(Get-Content src\Squeak.cs -Raw) -replace 'Version\("\d+\.\d+\.\d+\.0"\)', 'Version("1.0.0.0")' | Set-Content Old.cs -Encoding UTF8
& $csc /nologo /langversion:5 /target:winexe /out:SqueakOld.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll Old.cs
if ($LASTEXITCODE -ne 0) { throw 'The old copy did not build' }
if (-not (Test-Path $key)) { New-Item $key -Force | Out-Null }
Set-ItemProperty $key CheckForUpdates 1 -Type DWord
Invoke-Squeak .\SqueakOld.exe
if (-not (Read-Setting LastUpdateCheck)) { throw 'It did not look for updates' }
if (-not (Read-Setting ToldAbout)) { throw 'It did not say there is a newer version' }
"On: found version $(Read-Setting ToldAbout)"
