<#
.SYNOPSIS
    Creates the Google Play upload key and the android-signing.properties file that release builds read.
    Run it once, in your own terminal: it asks for a password. It never overwrites an existing key.

.EXAMPLE
    ./create-keystore.ps1
#>
param(
    # Outside the repository on purpose, so it can't be committed or lost with the working copy.
    [string]$KeystorePath = (Join-Path $HOME '.android-keystores\vstap-upload.keystore'),
    [string]$Alias = 'upload',
    [string]$Owner = 'CN=VladSupr'
)

$ErrorActionPreference = 'Stop'
$propertiesPath = Join-Path $PSScriptRoot 'android-signing.properties'
foreach ($path in $KeystorePath, $propertiesPath) {
    if (Test-Path $path) { throw "$path already exists. Nothing was changed." }
}

$match = Select-String -Path (Join-Path $PSScriptRoot 'ProjectSettings\ProjectVersion.txt') -Pattern 'm_EditorVersion:\s*(\S+)'
$keytool = "C:\Program Files\Unity\Hub\Editor\$($match.Matches[0].Groups[1].Value)\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
if (-not (Test-Path $keytool)) { throw "keytool not found at $keytool. Install Android Build Support in Unity Hub." }

function ConvertTo-PlainText([securestring]$Secure) { [System.Net.NetworkCredential]::new('', $Secure).Password }

$password = ConvertTo-PlainText (Read-Host 'New keystore password (Latin letters, digits and symbols, at least 8)' -AsSecureString)
if ($password -notmatch '^[\x21-\x7E]{8,}$') { throw 'Use at least 8 Latin letters, digits or symbols, without spaces.' }
if ($password -cne (ConvertTo-PlainText (Read-Host 'Repeat the password' -AsSecureString))) { throw 'The passwords do not match.' }

New-Item -ItemType Directory -Force (Split-Path $KeystorePath) | Out-Null
$KeystorePath = Join-Path (Resolve-Path (Split-Path $KeystorePath)).Path (Split-Path $KeystorePath -Leaf)

# Passed through the environment, so the password never shows up in a process list.
$env:VSTAP_STOREPASS = $password
try {
    & $keytool -genkeypair -keystore $KeystorePath -storetype PKCS12 -alias $Alias -dname $Owner `
        -keyalg RSA -keysize 4096 -validity 10950 -storepass:env VSTAP_STOREPASS
    if ($LASTEXITCODE -ne 0) { throw "keytool failed (exit $LASTEXITCODE)." }
}
finally { Remove-Item Env:VSTAP_STOREPASS }

# PKCS12 keystores use one password for the store and the key.
[System.IO.File]::WriteAllText($propertiesPath,
    "storeFile=$KeystorePath`nstorePassword=$password`nkeyAlias=$Alias`nkeyPassword=$password`n")

Write-Host "Created $KeystorePath" -ForegroundColor Green
Write-Host "Created $propertiesPath (ignored by git, contains the password in plain text)" -ForegroundColor Green
Write-Host 'Back up the keystore file and the password now, for example in a password manager.' -ForegroundColor Yellow
