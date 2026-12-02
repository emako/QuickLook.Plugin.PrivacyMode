$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'QuickLook.Plugin.PrivacyMode\QuickLook.Plugin.PrivacyMode.csproj'
$outDir = Join-Path $root 'QuickLook.Plugin.PrivacyMode\bin\Release'
$package = Join-Path $root 'QuickLook.Plugin.PrivacyMode.qlplugin'

dotnet build $project -c Release --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (Test-Path (Join-Path $outDir 'QuickLook.Common.dll')) {
    throw 'QuickLook.Common.dll must not be packed. The host already loads it.'
}

$names = @(
    'QuickLook.Plugin.PrivacyMode.dll',
    'Translations.config',
    'QuickLook.Plugin.Metadata.config'
)

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

if (Test-Path $package) { Remove-Item $package -Force }

$zip = [System.IO.Compression.ZipFile]::Open($package, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in $names) {
        $path = Join-Path $outDir $name
        if (-not (Test-Path -LiteralPath $path)) {
            throw "Missing $path"
        }

        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $path, $name) | Out-Null
    }
}
finally {
    $zip.Dispose()
}

Write-Output $package
