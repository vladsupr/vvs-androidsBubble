<#
.SYNOPSIS
    Headless builds and tests for the Unity project (same entry points CI would use).

.EXAMPLE
    ./build.ps1 test
    ./build.ps1 android-apk
    ./build.ps1 android-aab -Development
    ./build.ps1 ios            # exports an Xcode project to Builds/iOS (finish on a Mac)
#>
param(
    [Parameter(Position = 0)]
    [ValidateSet('test', 'android-apk', 'android-aab', 'ios')]
    [string]$Target = 'test',

    [string]$UnityPath,

    [switch]$Development
)

$ErrorActionPreference = 'Stop'
$projectPath = $PSScriptRoot

function Find-Unity {
    $hubEditors = 'C:\Program Files\Unity\Hub\Editor'
    $versionFile = Join-Path $projectPath 'ProjectSettings\ProjectVersion.txt'
    if (Test-Path $versionFile) {
        $match = Select-String -Path $versionFile -Pattern 'm_EditorVersion:\s*(\S+)'
        if ($match) {
            $candidate = Join-Path $hubEditors "$($match.Matches[0].Groups[1].Value)\Editor\Unity.exe"
            if (Test-Path $candidate) { return $candidate }
        }
    }
    $newest = Get-ChildItem $hubEditors -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending | Select-Object -First 1
    if ($newest) {
        $candidate = Join-Path $newest.FullName 'Editor\Unity.exe'
        if (Test-Path $candidate) { return $candidate }
    }
    throw 'Unity editor not found. Install it via Unity Hub or pass -UnityPath.'
}

if (-not $UnityPath) { $UnityPath = Find-Unity }
Write-Host "Unity: $UnityPath"

$logFile = Join-Path $projectPath "Logs\build-$Target.log"
New-Item -ItemType Directory -Force (Split-Path $logFile) | Out-Null

switch ($Target) {
    'test' {
        $results = Join-Path $projectPath 'TestResults-EditMode.xml'
        $unityArgs = @('-batchmode', '-projectPath', $projectPath, '-runTests', '-testPlatform', 'EditMode',
            '-testResults', $results, '-logFile', $logFile)
    }
    default {
        $method, $buildTarget = switch ($Target) {
            'android-apk' { 'Game.Editor.BuildScript.BuildAndroidApk', 'Android' }
            'android-aab' { 'Game.Editor.BuildScript.BuildAndroidAab', 'Android' }
            'ios'         { 'Game.Editor.BuildScript.BuildIos', 'iOS' }
        }
        $unityArgs = @('-batchmode', '-quit', '-projectPath', $projectPath, '-buildTarget', $buildTarget,
            '-executeMethod', $method, '-logFile', $logFile)
        if ($Development) { $unityArgs += '-development' }
    }
}

# Piping to Out-Null makes PowerShell wait for the (GUI-subsystem) Unity process and set $LASTEXITCODE.
& $UnityPath @unityArgs | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host "FAILED (exit $LASTEXITCODE). Log: $logFile" -ForegroundColor Red
    exit $LASTEXITCODE
}
Write-Host "OK. Log: $logFile" -ForegroundColor Green
