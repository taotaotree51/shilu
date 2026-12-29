# Shilu for Mac

[简体中文](macos.zh-CN.md) · [Project](../README.en.md) · [Mac release](https://github.com/taotaotree51/shilu/releases/tag/v1.0.1-macos)

## Install and set up

1. Download `Shilu-v1.0.1-macOS-universal.dmg` and the matching `.sha256` file. The same image targets Apple silicon and Intel on macOS 14 or later.
2. Open Terminal in the download directory and run `shasum -a 256 -c Shilu-v1.0.1-macOS-universal.dmg.sha256`. After the OK result, open the disk image, drag Shilu into Applications, eject the image and launch Shilu from Applications.
3. This preview has an ad-hoc signature. It lacks Developer ID signing and Apple notarization. If macOS cannot verify the developer, check the project source and checksum first. Only if you trust the app, consult [Apple’s instructions](https://support.apple.com/en-us/102445) for the options in System Settings → Privacy & Security. Stop if macOS flags damage or malware.
4. Open 设置 (Settings) and click 安装处理组件 (Install components). Setup downloads Python 3.12 and the media and transcription dependencies. The first transcription also downloads Whisper small.
5. For notes, select the vault root containing `.obsidian`, enter your DeepSeek API key and click 验证并保存 (Verify and save). The key goes into macOS Keychain. For video downloads alone, choose a destination folder. No key is required.

## Use the app

- In 提取与下载, paste one or more share links, then click 下载视频 (Download) or 提取笔记 (Extract notes). 本地音视频 lets you pick local media.
- In 作者作品, load a creator or post URL. Scroll or page through the official site and click 添加本页作品 to collect visible posts. Filter and select entries for batch actions. Availability depends on the platform. Web sign-in cookies are not passed to the download process.
- In 重新整理, select Markdown files in the vault. After confirmation, Shilu sends the note text to DeepSeek and creates separate revisions. The UI and summaries are in Simplified Chinese. Chinese transcription and still capture run locally. See [Privacy](../SECURITY.md).

## Troubleshooting and removal

- Check disk space and access to GitHub and PyPI if setup fails. Retry in Settings. The initial model download also requires Hugging Face.
- Try a fresh public share link or a local file you have permission to use. 在访达中显示 reveals completed files in Finder.
- Components and models live in `~/Library/Application Support/Shilu`. Remove the key from Settings before uninstalling if desired. Removing the app leaves the runtime, models and notes on disk.

## Build from source

On a Mac with Xcode and Python 3, run the commands in the [Actions workflow](../.github/workflows/macos.yml) in order. The preparation script verifies both uv slices. The runtime script installs dependencies and tests use a temporary vault. Finally, `bash macos/build.sh` compiles the SwiftUI app and produces a verified disk image and SHA-256 file under `build/`.
