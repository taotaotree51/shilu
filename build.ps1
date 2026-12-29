# Build the Windows x64 client. / 构建 Windows x64 客户端。
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$sdks=@(dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^(\d+\.\d+\.\d+) \[(.+)\]$') {
        $v=[Version]$Matches[1]
        if ($v.Major -ge 8) {
            [PSCustomObject]@{Version=$v;Root=$Matches[2]}
        }
    }
})
$chosen=$sdks | Sort-Object Version -Descending | Select-Object -First 1
if (!$chosen) {throw '需要稳定版 .NET SDK 8 或更高版本 / Stable .NET SDK 8+ required'}
$compiler=Join-Path $chosen.Root "$($chosen.Version)\Roslyn\bincore\csc.dll"
$refs=@('mscorlib','System','System.Core','System.Security','System.Web.Extensions','System.Windows.Forms','System.Xaml','System.Xml','System.Drawing','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase') | ForEach-Object {"/r:$fw\$_.dll"}
$version='1.0.3595.46'
$package="microsoft.web.webview2.$version"
$nuget=if ($env:NUGET_PACKAGES) {$env:NUGET_PACKAGES} else {Join-Path $HOME '.nuget\packages'}
$archive=Join-Path $nuget "microsoft.web.webview2\$version\$package.nupkg"
$cache=Join-Path $PSScriptRoot '.build'
$out=Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $out,$cache | Out-Null
$zip=Join-Path $cache "$package.zip"
if (Test-Path -LiteralPath $archive) {
    Copy-Item -LiteralPath $archive -Destination $zip -Force
} else {
    Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/$package.nupkg" -OutFile $zip
}
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne 'F448C20859199ECD846A7D693710D143A8CD019AD1DCDC4CD6332D842D871054') {
    throw 'WebView2 包校验失败 / WebView2 package checksum mismatch'
}
$sdk=Join-Path $cache $package
Expand-Archive -LiteralPath $zip -DestinationPath $sdk -Force
foreach($lib in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll'){
    Copy-Item -LiteralPath "$sdk\lib\net462\$lib" -Destination $out -Force
    $refs+="/r:$out\$lib"
}
Copy-Item -LiteralPath "$sdk\runtimes\win-x64\native\WebView2Loader.dll" -Destination $out -Force
foreach ($notice in 'LICENSE','NOTICE') {
    Copy-Item -LiteralPath "$sdk\$notice.txt" -Destination "$out\WebView2-$notice.txt" -Force
}
dotnet $compiler /nologo /noconfig /nostdlib+ /target:winexe /platform:x64 /langversion:latest /optimize+ /deterministic+ /utf8output /out:dist\Shilu.exe /win32icon:src\Shilu.ico /resource:src\Shilu.ico,Shilu.ico /resource:src\engine.py,engine.py /resource:src\Main.xaml,Main.xaml @refs src\App.cs src\Creator.cs
if ($LASTEXITCODE -ne 0) {throw '构建失败 / Build failed'}
Write-Output '构建完成 / Built dist\Shilu.exe'
