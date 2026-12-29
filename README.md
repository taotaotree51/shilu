<p align="center"><img src="src/Shilu.png" alt="拾录" width="88"></p>
<h1 align="center">拾录 · Shilu</h1>
<p align="center"><b>单条下载视频，按作者批量保存，也能一键提取 Obsidian 图文笔记。</b></p>
<p align="center"><b>简体中文</b> · <a href="README.en.md">English</a> · <a href="https://github.com/taotaotree51/shilu/releases/tag/v1.0.0">下载 Windows 版</a> · <a href="https://github.com/taotaotree51/shilu/releases/tag/v1.0.1-macos">下载 Mac 版</a> · <a href="docs/guide.zh-CN.md">使用指南</a></p>

拾录是 Windows 和 macOS 上的视频下载工具。粘贴抖音、B 站或小红书链接，就能把视频保存为 MP4。想收藏一位作者的系列教程，可以打开作者主页，勾选多条作品批量下载。**只下载视频，无需 API Key，也不用安装 Obsidian。**

想把视频整理成笔记，点「提取笔记」。拾录会在本机转写语音，用 DeepSeek 整理要点，再将时间戳和可用的原片截图一起写入 Obsidian。

![拾录的链接输入、下载和笔记提取界面](docs/desktop.png)

## 选择要做的事

| 我想… | 点哪里 | 结果 |
| --- | --- | --- |
| 保存视频 | 下载视频 | 将可获取的视频保存成 MP4，无需 API Key |
| 学习一段教程 | 提取笔记 | 在本机转写，交给 DeepSeek 整理，写入所选 Obsidian 库 |
| 选择多条内容 | 作者作品 | 搜索标题、勾选作品，批量下载或提取 |
| 整理已有资料 | 重新整理 | 选中一篇笔记，确认后另存整理版，保留原文 |

支持本地音视频和小红书图文。默认按中文语音识别，界面为简体中文。平台可能限制作品列表、媒体清晰度或访问权限。请只处理你有权访问和保存的内容。

## macOS 安装

[下载通用 DMG](https://github.com/taotaotree51/shilu/releases/tag/v1.0.1-macos)，适用于 macOS 14 及以上的 Apple 芯片和 Intel Mac。把 Shilu 拖入「应用程序」，在「设置」安装处理组件并选择下载目录。提取笔记时再选择库目录并将密钥存入钥匙串。此版本采用临时签名，未经 Apple 公证。详见 [Mac 安装与故障排查](docs/macos.zh-CN.md)。

## Windows 安装

1. 从 [Releases](https://github.com/taotaotree51/shilu/releases/tag/v1.0.0) 下载并解压 **Shilu-v1.0.0-win-x64.zip**，保留整个文件夹。
2. 准备 Windows 10/11 x64、.NET Framework 4.8、WebView2 Runtime、Python 3.12 x64，并将 FFmpeg 和 FFprobe 加入 PATH。详见[安装步骤](docs/guide.zh-CN.md#安装)。
3. 在解压目录打开 PowerShell，先检查脚本内容，再运行以下命令。脚本创建当前用户专用的 Python 环境，并下载 Whisper small 模型。

```powershell
.\scripts\setup.ps1
.\Shilu.exe
```

只下载视频可在安装时加 `-SkipModel`。生成视频笔记前请再运行一次完整安装。要写入笔记，请在「连接设置」选择含 `.obsidian` 的库根目录，填写自己的 DeepSeek API Key 并保存。无需安装 Obsidian REST API 插件。

## 数据去向

- 单独下载不调用 DeepSeek。粘贴链接不会自动创建任务。
- 提取时，标题、转写文字及可用的原帖正文会发送给 DeepSeek。重新整理时发送所选笔记的标题和正文。API 用量由你的账号承担。
- 音视频处理与截图在本机完成。密钥通过 macOS 钥匙串或 Windows 当前用户的 DPAPI 保存。请先阅读[隐私与安全说明](SECURITY.md)。

## 项目文档

[使用与故障排查](docs/guide.zh-CN.md) · [构建、架构与测试](docs/development.zh-CN.md) · [贡献指南](CONTRIBUTING.md) · [更新记录](CHANGELOG.md) · [依赖与权利说明](NOTICE.md)
