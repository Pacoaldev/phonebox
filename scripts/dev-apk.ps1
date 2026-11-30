<#
.SYNOPSIS
  Builds the Android panel from this checkout and installs it on the connected phone, keeping the app's data.
.DESCRIPTION
  Builds android\app\build\outputs\apk\release\app-release.apk and runs "adb install -r" on the one connected phone.
  Without a signing key configured, the release build falls back to the debug keystore, so an app installed this way
  can only ever be replaced by another build made here: the update button in Settings installs a release APK signed
  with the CI key, and Android refuses to replace an app whose signature differs.
  The activity is started after the install because the agent reads the phone app's version from its requests: a phone
  whose new app was never opened keeps reporting the old version.
  Use scripts\install.ps1 -Apk -BuildApk to install the agent and the panel together.
.EXAMPLE
  .\scripts\dev-apk.ps1              # build and install on the only connected phone
  .\scripts\dev-apk.ps1 -Serial XYZ  # pick a phone when several are connected
  .\scripts\dev-apk.ps1 -SkipBuild   # install the APK that is already built
#>
param(
    [string]$Serial,     # phone serial when several devices are connected
    [switch]$SkipBuild,  # install the last build instead of rebuilding it
    [string]$Adb         # adb executable when it is not on PATH or in the Android SDK
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
. (Join-Path $PSScriptRoot 'install-apk.ps1')
$apk = Join-Path $root 'android\app\build\outputs\apk\release\app-release.apk'
if (-not $SkipBuild) {
    Write-Host '==> Building the Android panel'
    Push-Location (Join-Path $root 'android')
    try { .\gradlew.bat assembleRelease --console=plain -q } finally { Pop-Location }
    if ($LASTEXITCODE) { throw "Android release build failed (exit code $LASTEXITCODE); nothing was installed" }
}
if (-not (Test-Path -LiteralPath $apk -PathType Leaf)) { throw "no APK at $apk; run without -SkipBuild" }
if (-not $Adb) {
    $sdkApk = foreach ($sdk in @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT, (Join-Path $env:LOCALAPPDATA 'Android\Sdk'))) {
        if ($sdk -and (Test-Path -LiteralPath $sdk -PathType Container)) { Join-Path $sdk 'platform-tools\adb.exe' }
    }
    $Adb = $sdkApk | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (-not $Adb) { $Adb = (Get-Command adb -ErrorAction SilentlyContinue).Source }
if (-not $Adb) { throw 'adb not found: passed -Adb, add platform-tools to PATH, or winget install Google.PlatformTools' }
# adb answers on stderr for its own daemon lines, which Windows PowerShell 5.1 turns into errors under Stop
$old = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
try { $devices = @(& $Adb devices 2>&1 | Select-Object -Skip 1 | Where-Object { $_ -match '^\S+\s+device$' } | ForEach-Object { ($_ -split '\s+')[0] }) }
finally { $ErrorActionPreference = $old }
if (-not $Serial) {
    if ($devices.Count -eq 1) { $Serial = $devices[0] }
    elseif ($devices.Count -eq 0) { throw 'no phone connected: plug it in over USB (its panel shows up in Settings › Phones)' }
    else { throw "several phones connected ($($devices -join ', ')): pass -Serial" }
}
elseif ($Serial -notin $devices) { throw "phone $Serial is not connected ($($devices -join ', '))" }
Write-Host "==> Installing on $Serial"
Install-PhoneBoxApk -Adb $Adb -ApkPath $apk -Serial $Serial
# the agent reads the app version from the phone's requests: an unopened app keeps reporting the old one
$old = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
try { $null = & $Adb -s $Serial shell am start -n net.oxog.phonebox.deskpanel/.MainActivity 2>&1 }
finally { $ErrorActionPreference = $old }
Write-Host '==> Done: the panel on the phone is this build'
