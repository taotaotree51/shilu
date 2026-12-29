<p align="center"><img src="src/Shilu.png" alt="Shilu" width="88"></p>
<h1 align="center">Shilu · 拾录</h1>
<p align="center">Turn a video link into an Obsidian note with timestamps and stills from the source.</p>
<p align="center"><a href="README.md">简体中文</a> · <b>English</b> · <a href="https://github.com/taotaotree51/shilu/releases/latest">Download for Windows</a> · <a href="docs/guide.en.md">User guide</a></p>

Shilu is a native Windows x64 desktop app. Paste a share message from Douyin, Bilibili or Xiaohongshu, then choose whether to save the video or extract notes. You can also work through a selection of posts from one creator.

![Shilu desktop showing the link field, download and note actions](docs/desktop.png)

## Choose an action

| Goal | Chinese UI label | What happens |
| --- | --- | --- |
| Save a video | 下载视频 | Saves an available MP4 without an API key |
| Study a tutorial | 提取笔记 | Transcribes locally, asks DeepSeek for a summary and writes it to your vault |
| Select multiple posts | 作者作品 | Filters by title and queues selected downloads or notes |
| Revisit an existing note | 重新整理 | Creates a separate revision after confirmation and keeps the original |

Local media and Xiaohongshu text posts with pictures are supported. The interface and summaries are in Simplified Chinese. Speech recognition assumes Chinese audio. Platforms can restrict listings, video quality or access. Only process material you have permission to access and save.

## Get started

1. Download **Shilu-v1.0.0-win-x64.zip** from [Releases](https://github.com/taotaotree51/shilu/releases/latest). Extract the entire folder.
2. Use Windows 10/11 x64 with .NET Framework 4.8, WebView2 Runtime, Python 3.12 x64, FFmpeg and FFprobe. See the [installation guide](docs/guide.en.md#installation).
3. Open PowerShell in the extracted folder. Review the setup script, then run the following commands. Setup creates a per-user Python environment and downloads Whisper small.

```powershell
.\scripts\setup.ps1
.\Shilu.exe
```

For downloads only, use `-SkipModel`. Run setup again without that flag before extracting video notes. Under **连接设置** (Settings), choose the vault folder containing `.obsidian` and save your own DeepSeek API key. Shilu writes Markdown directly to disk. No Obsidian REST plugin is required.

## Where your data goes

- Pasting text does not start a task. Downloading alone does not call DeepSeek.
- Note extraction sends titles, transcripts and available post text to DeepSeek. Revising a note sends its title and body. You pay for API usage through your account.
- Media processing and still capture happen locally. Windows DPAPI protects the stored key for the current user. Read the [privacy and security notes](SECURITY.md).

## Documentation

[Usage and troubleshooting](docs/guide.en.md) · [Build, architecture and tests](docs/development.en.md) · [Contributing](CONTRIBUTING.md) · [Changelog](CHANGELOG.md) · [Dependencies and rights](NOTICE.md)
