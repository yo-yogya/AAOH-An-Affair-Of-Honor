param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe',
    [switch]$Install,
    [string]$Device
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$logPath = Join-Path $projectRoot 'Logs\aaoh-build.log'
$apkPath = Join-Path $projectRoot 'Builds\Android\AAOH-CameraGate.apk'
if (-not (Test-Path -LiteralPath $Unity)) { throw "Unity editor not found: $Unity" }
if (-not $env:JAVA_HOME -or -not (Test-Path $env:JAVA_HOME)) {
    $jdkCandidate = 'C:\Program Files\Microsoft\jdk-17.0.20.101-hotspot'
    if (Test-Path $jdkCandidate) {
        $env:JAVA_HOME = $jdkCandidate
        $env:PATH = "$jdkCandidate\bin;" + $env:PATH
    }
}
$buildArgs = @('-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $projectRoot + '"'), '-buildTarget', 'Android', '-executeMethod', 'AAOH.Editor.AAOHBuild.BuildCameraGate', '-logFile', ('"' + $logPath + '"'))
$process = Start-Process -FilePath $Unity -ArgumentList $buildArgs -PassThru -WindowStyle Hidden
# Start-Process -Wait also waits on Unity's persistent compiler/licensing helpers.
# Wait only for the editor whose exit code determines this build's result.
$process.WaitForExit()
$process.Refresh()
if ($process.ExitCode -ne 0) { Get-Content -LiteralPath $logPath -Tail 70; throw "Unity failed with exit code $($process.ExitCode)." }
if (-not (Test-Path -LiteralPath $apkPath)) { throw 'Unity exited without producing an APK.' }
Get-Item -LiteralPath $apkPath | Select-Object FullName, Length, LastWriteTime
if ($Install) {
    if (-not $Device) { throw 'Pass -Device with an authorized serial from adb devices -l.' }
    $adbPath = Join-Path (Split-Path -Parent $Unity) 'Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
    & $adbPath -s $Device install -r $apkPath
    if ($LASTEXITCODE -ne 0) { throw 'APK installation failed.' }
    & $adbPath -s $Device shell monkey -p com.aaoh.spellcasting -c android.intent.category.LAUNCHER 1
    if ($LASTEXITCODE -ne 0) { throw 'App launch failed.' }
}
