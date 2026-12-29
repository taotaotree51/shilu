# Produce an allowlisted ZIP and checksum. / 仅打包清单中的文件，并生成校验值。
[CmdletBinding()]
param([ValidatePattern('^v[0-9]+\.[0-9]+\.[0-9]+$')][string]$Version='v1.0.0')
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Join-Path $PSScriptRoot '..')
& .\build.ps1
$name="Shilu-$Version-win-x64"
$dir=Join-Path (Get-Location).Path 'artifacts'
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$zip=Join-Path $dir "$name.zip"
$files=@(
    'dist/Shilu.exe','dist/Microsoft.Web.WebView2.Core.dll','dist/Microsoft.Web.WebView2.Wpf.dll',
    'dist/WebView2Loader.dll','dist/WebView2-LICENSE.txt','dist/WebView2-NOTICE.txt',
    'README.md','README.en.md','SECURITY.md','CHANGELOG.md','CONTRIBUTING.md','NOTICE.md',
    'scripts/setup.ps1','requirements.txt','src/Shilu.png','docs/desktop.png',
    'docs/guide.zh-CN.md','docs/guide.en.md','docs/development.zh-CN.md','docs/development.en.md'
)
Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path -LiteralPath $zip) {throw '该版本已存在 / Archive already exists'}
$bundle=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($relative in $files) {
        $actual=(Resolve-Path -LiteralPath $relative).Path
        $entry=$relative -replace '^dist/',''
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($bundle,$actual,"$name/$entry") | Out-Null
    }
} finally {
    $bundle.Dispose()
}
$hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath "$zip.sha256" -Value "$hash  $name.zip" -Encoding ascii
Write-Output "$hash  $name.zip"
