# Run from the unpacked release or the source checkout.
# 在解压后的发行包或源码目录中运行。
[CmdletBinding()]
param(
    [string]$Python='python.exe',
    [switch]$SkipModel
)
$ErrorActionPreference='Stop'
$base=Join-Path $env:LOCALAPPDATA 'ShiLuNotes'
$runtime=Join-Path $base 'runtime'
$venv=Join-Path $runtime 'Scripts\python.exe'
if (!(Test-Path -LiteralPath $venv)) {
    & $Python -c "import sys; assert sys.version_info[:2] == (3,12) and sys.maxsize > 2**32, 'Use Python 3.12 x64'"
    if ($LASTEXITCODE -ne 0) {throw '需要 Python 3.12 x64 / Python 3.12 x64 required'}
    & $Python -m venv $runtime
    if ($LASTEXITCODE -ne 0) {throw '创建环境失败 / Could not create virtual environment'}
}
& $venv -I -m pip install --disable-pip-version-check -r (Join-Path $PSScriptRoot '..\requirements.txt')
if ($LASTEXITCODE -ne 0) {throw '依赖安装失败 / Dependency installation failed'}
& $venv -I -c "import requests, PIL, faster_whisper"
if ($LASTEXITCODE -ne 0) {throw '依赖检查失败 / Python import check failed'}
if (!$SkipModel -and !$env:SHILU_MODEL_DIR) {
    $model=Join-Path $base 'models\small'
    Write-Output '下载本地转写模型 / Downloading the Whisper small model'
    & $venv -I -c "from faster_whisper.utils import download_model; import sys; download_model('small', output_dir=sys.argv[1])" $model
    if ($LASTEXITCODE -ne 0) {throw '模型安装失败 / Model setup failed'}
}
foreach ($cmd in 'ffmpeg.exe','ffprobe.exe') {
    if (!(Get-Command $cmd -ErrorAction SilentlyContinue)) {
        Write-Warning "$cmd 未加入 PATH / Missing from PATH"
    }
}
Write-Output 'Python 环境已就绪，请重新启动拾录 / Python is ready. Restart Shilu.'
