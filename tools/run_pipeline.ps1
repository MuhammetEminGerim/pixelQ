param([switch]$SkipBuild, [switch]$SelfTest, [switch]$PersistTest, [string]$SaveDir = "")
# Filiz: Unity batchmode ile Windows build alir, ardindan ekran goruntusu turunu ya da testleri calistirir.
$root = Split-Path -Parent $PSScriptRoot
$unity = "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe"

if (-not (Test-Path "$root\Logs")) { New-Item -ItemType Directory -Path "$root\Logs" | Out-Null }

if (-not $SkipBuild) {
    Remove-Item "$root\Logs\build.log" -ErrorAction SilentlyContinue
    Start-Process -FilePath $unity -ArgumentList '-batchmode','-quit','-projectPath',$root,'-executeMethod','Filiz.EditorTools.ProjectSetup.BuildWindows','-logFile',"$root\Logs\build.log" | Out-Null
    Start-Sleep -Seconds 5
    $dl = (Get-Date).AddMinutes(12)
    while ((Get-Process Unity -ErrorAction SilentlyContinue) -and (Get-Date) -lt $dl) { Start-Sleep -Seconds 4 }
    Select-String -Path "$root\Logs\build.log" -Pattern "error CS|Build sonucu" | ForEach-Object { $_.Line } | Select-Object -Unique | Write-Output
}

if ($SelfTest) {
    Remove-Item "$root\Logs\selftest.log" -ErrorAction SilentlyContinue
    $p = Start-Process -FilePath "$root\Build\Filiz.exe" -ArgumentList '-screen-width','960','-screen-height','540','-screen-fullscreen','0','-selftest','-logFile',"$root\Logs\selftest.log" -PassThru
    $deadline = (Get-Date).AddSeconds(150)
    while (-not $p.HasExited -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 700; $p.Refresh() }
    if (-not $p.HasExited) { $p.Kill(); Write-Output "KILLED timeout" } else { Write-Output "EXITED $($p.ExitCode)" }
    Select-String -Path "$root\Logs\selftest.log" -Pattern "TEST |SELFTEST|Exception|NullReference|Audio clips" | ForEach-Object { $_.Line } | Select-Object -First 50
    return
}

if ($PersistTest) {
    $sdir = "$root\Logs\persisttest_save"
    Remove-Item $sdir -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item "$root\Logs\persist.log" -ErrorAction SilentlyContinue
    $p = Start-Process -FilePath "$root\Build\Filiz.exe" -ArgumentList '-screen-width','960','-screen-height','540','-screen-fullscreen','0','-persisttest','-savedir',$sdir,'-logFile',"$root\Logs\persist.log" -PassThru
    $deadline = (Get-Date).AddSeconds(90)
    while (-not $p.HasExited -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 700; $p.Refresh() }
    if (-not $p.HasExited) { $p.Kill(); Write-Output "KILLED timeout" } else { Write-Output "EXITED $($p.ExitCode)" }
    Select-String -Path "$root\Logs\persist.log" -Pattern "PERSIST|Exception|NullReference" | ForEach-Object { $_.Line } | Select-Object -First 20
    return
}

if (-not (Test-Path "$root\shots")) { New-Item -ItemType Directory -Path "$root\shots" | Out-Null }
Remove-Item "$root\shots\*" -ErrorAction SilentlyContinue
Remove-Item "$root\Logs\player.log" -ErrorAction SilentlyContinue

$exeArgs = @('-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-shots',"$root\shots",'-logFile',"$root\Logs\player.log")
if ($SaveDir -ne "") { $exeArgs += @('-savedir', $SaveDir) }
$p = Start-Process -FilePath "$root\Build\Filiz.exe" -ArgumentList $exeArgs -PassThru
$deadline = (Get-Date).AddSeconds(100)
while (-not $p.HasExited -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 700; $p.Refresh() }
if (-not $p.HasExited) { $p.Kill(); Write-Output "KILLED timeout" } else { Write-Output "EXITED $($p.ExitCode)" }
Get-ChildItem "$root\shots" | Select-Object Name, Length | Format-Table
if (Test-Path "$root\Logs\player.log") {
    Select-String -Path "$root\Logs\player.log" -Pattern "\[Filiz\]|Exception|Error|NullReference" | ForEach-Object { $_.Line } | Select-Object -First 40
}
