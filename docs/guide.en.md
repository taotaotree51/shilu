# Shilu user guide

[简体中文](guide.zh-CN.md) · [Overview](../README.en.md)

[Mac installation and usage](macos.en.md) · Windows instructions below.

## Installation

Use a 64-bit x86 Windows 10 or 11 machine. Extract the entire [Windows release](https://github.com/taotaotree51/shilu/releases/tag/v1.0.0) and keep the DLLs beside Shilu.exe. For source archives, follow the [build guide](development.en.md).

| Component | Purpose |
| --- | --- |
| [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) or later | Native WPF application |
| [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) | Creator pages and interactive platform sign-in |
| [Python 3.12 x64](https://www.python.org/downloads/windows/) | Worker runtime. Add Python to PATH when installing |
| [FFmpeg and FFprobe](https://ffmpeg.org/download.html) | Combining streams, checking output and capturing stills. Put the directory containing both tools on PATH |
| [Obsidian](https://obsidian.md/download) and a [DeepSeek API key](https://platform.deepseek.com/api_keys) | Required for note generation and revisions. Optional for downloads |

In PowerShell, switch to the extracted folder, check your tools, review the script and run setup.

```powershell
python --version
ffmpeg -version
ffprobe -version
.\scripts\setup.ps1
.\Shilu.exe
```

To select a particular interpreter, run `.\scripts\setup.ps1 -Python 'D:\Python312\python.exe'`. For downloads alone, run `.\scripts\setup.ps1 -SkipModel`. If Windows blocks the script, review its contents and verify the release checksum before following your organization's execution policy.

Setup downloads Whisper small from Hugging Face to `%LOCALAPPDATA%\ShiLuNotes\models\small`. To reuse an existing compatible faster-whisper small model, set `SHILU_MODEL_DIR` to the complete model directory before starting the app. A model.bin file alone may lack tokenizer files.

## Your first note

1. In **连接设置** (Settings), pick the vault root containing `.obsidian`. Start with a test vault if you prefer.
2. Enter your own DeepSeek API key and click **保存并验证** (Save and verify). **已保存，自动使用** means the saved key will be reused. Testing the connection reads the model list. Note generation also requires available API credit.
3. Return to **新建笔记** (New note) and paste a complete share message. The surrounding caption and hashtags can stay.
4. Choose **详解** (Detailed), **速览** (Brief) or **实操** (Practical). Keep **保留配图** checked for illustrations. Click **提取笔记** (Extract notes).
5. Click **打开笔记** (Open note) when the task finishes. Video notes include a source reference, summary, timestamped sections and available frames. Check names, numbers and important conclusions against the source.

Automatic classification uses the Chinese folders 游戏 (Games), 资源 (Resources) and 知识 (Knowledge). You can pick a folder manually. Images live under the category's `attachments` directory. Notes are UTF-8 Markdown. Shilu leaves home and index pages alone.

## Downloads and batches

**Save a video.** Paste one or more links and select **下载视频** (Download video). The default is `Downloads\拾录` in your user profile. Both **更改目录** buttons use the same download setting. Existing filenames are skipped. Downloading does not call DeepSeek or write to Obsidian.

**Select a creator's posts.** Paste a video, post or profile link and click **作者作品** (Creator posts). The first link identifies the creator. Alternatively, go to **作者作品** in the sidebar, paste the link and click **提取作品** (Load posts). Search titles and select individual posts or all filtered results. Selections persist across filters, so check the total.

- **下载选中视频** saves videos and prompts before skipping text posts in a mixed batch.
- **提取选中笔记** uses the New note settings for category, style and illustrations. Confirm to queue one summary per selected item.
- **作者主页 / 登录** opens the official creator page for sign-in or verification. Close it to return to the list. Click **继续加载** (Continue loading) if needed. Some platforms only expose a subset of posts. Grey Xiaohongshu rows have no usable link. Try the individual share link instead.

**Import local media.** **本地导入** starts note generation after you pick local files. Queues last for the current session. Closing the app stops unfinished tasks.

## Platform differences

| Source | Supported input and behavior |
| --- | --- |
| Douyin | Public video URL or v.douyin.com share link |
| Bilibili | BV ID, video URL or b23.tv link. The p parameter selects a part, defaulting to part one |
| Xiaohongshu | xhslink.com links, public posts or creator profiles. Keep the original share parameters. Video notes may include the caption. Image posts use the written text and up to five accessible original images. No OCR |
| Local file | Chinese speech transcription. Silent clips or minimal speech may not produce notes |

## Revise an existing note

Under **重新整理** (Revise), search by filename or folder, select a note and choose a destination and style. Click **整理并另存一版** and review the prompt before sending the body to DeepSeek. The revision links to the original file. The original note and attachments remain intact. The video is not fetched again. See [data handling](../SECURITY.md).

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| The app or connection check fails | Extract every file. Check Python, network, WebView2 and dependencies. Restart after setup |
| A saved key cannot generate a note | Check the vault path, key permissions and credit. Use **测试连接** to retry the connection test |
| Missing model | Rerun setup without -SkipModel or check SHILU_MODEL_DIR. A compatible cached BiliNote small model may also work |
| Missing posts or download failure | Check access, refresh the share link or import an authorized local copy. Profile sign-in does not ensure every video can be downloaded |
| Oversized input | Online media is limited to 420 MiB per file. Model input is limited to 135,000 characters of material. Split long sources |
| No stills | Check FFmpeg, the illustration option and the video stream. Dark, repetitive or unavailable frames may reduce the maximum of five images |
| Interrupted job | Retry from the current window. Forced cancellation can leave a Shilu- temporary folder |

To update, close the app and extract the new release to a new folder. Settings persist in your local profile. To uninstall, remove the key in Settings and delete the application folder. If you also want to remove models, configuration and creator sessions, close the app and review `%LOCALAPPDATA%\ShiLuNotes` before removing it. MP4 files and vault notes are stored separately.
