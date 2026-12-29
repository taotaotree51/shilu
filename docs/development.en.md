# Building and development

[简体中文](development.zh-CN.md) · [Overview](../README.en.md)

## Run from source

Use Windows x64 with a stable [.NET SDK](https://dotnet.microsoft.com/download) version 8 or newer, .NET Framework 4.8, PowerShell, Git and the [runtime prerequisites](guide.en.md#installation). Run these commands from a working directory of your choice.

```powershell
git clone https://github.com/taotaotree51/shilu.git
Set-Location shilu
.\scripts\setup.ps1
.\build.ps1
.\dist\Shilu.exe
```

The build uses Roslyn from the newest installed stable SDK and WPF assemblies from the system .NET Framework directory. It first checks the NuGet cache for Microsoft.Web.WebView2 1.0.3595.46, downloads the package from NuGet if needed and checks its SHA-256. The dist folder contains the executable, three WebView2 DLLs and two third-party notices.

| Entry point | Responsibility |
| --- | --- |
| `src/App.cs`, `src/Main.xaml` | WPF window, queue, settings, key storage and process communication |
| `src/Creator.cs` | Creator pages, sign-in window, filtering, deduplication and selection |
| `src/engine.py` | Platform adapters, downloads, FFmpeg, transcription, DeepSeek and Markdown output |
| `scripts/setup.ps1` | Isolated Python runtime, requirements and model setup |
| `tests/test_engine.py` | Regression tests with a temporary vault and synthetic data |

## Data flow

The desktop client starts one Python process per job. The executable embeds the XAML, icon and Python source. The worker receives a fixed number of UTF-8 source bytes followed by a JSON line on standard input. It emits tab-separated status lines. Avoid logging raw jobs because they can contain an API key and personal paths.

The extraction path resolves the source, checks for duplicates, retrieves the media and transcribes Chinese speech on the CPU. DeepSeek returns structured notes. The worker samples timestamped frames and filters dark or similar ones. Attachments are written first. The note is staged in a temporary file in the destination directory before it receives a new name. A failed job can leave unreferenced attachments. A revision starts from an existing note's text and creates a separate file.

## Environment and testing

The app looks for `%LOCALAPPDATA%\ShiLuNotes\runtime\Scripts\python.exe`, then python.exe on PATH. Set `SHILU_PYTHON` to select a Python executable or `SHILU_MODEL_DIR` to point to a complete model directory.

```powershell
$runtime = Join-Path $env:LOCALAPPDATA 'ShiLuNotes\runtime\Scripts\python.exe'
& $runtime -m unittest discover -s tests -v
$p = Start-Process .\dist\Shilu.exe -ArgumentList '--selftest' -PassThru -Wait
$p.ExitCode
Get-Content .\dist\selftest.log
```

Unit tests use fictional IDs and temporary directories. The startup check loads the window and exercises the missing-key path with separate settings. Expect exit code 0 and a log starting with OK. Neither test calls a paid model. Live platform checks are separate.

Before publishing, use authorized examples to check manual start, downloads, creator lists, batch selection, a temporary vault, duplicate detection and note revisions. Run `.\scripts\package.ps1` to rebuild and package an explicit file list with a SHA-256 checksum. Never ship a local workspace, personal sample media or browser profiles.
