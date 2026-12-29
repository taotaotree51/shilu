# 拾录使用指南

[English](guide.en.md) · [返回首页](../README.md)

[Mac 版安装与使用](macos.zh-CN.md) · 以下步骤适用于 Windows。

## 安装

使用 Windows 10 或 11 的 x64 版本。解压 [Windows 发行包](https://github.com/taotaotree51/shilu/releases/tag/v1.0.0)，将 Shilu.exe 和同目录的 DLL 放在一起。源代码压缩包需要[自行构建](development.zh-CN.md)。

| 组件 | 用途 |
| --- | --- |
| [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) 或更高版本 | 启动原生 WPF 客户端 |
| [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) | 在作者作品页中打开平台主页 |
| [Python 3.12 x64](https://www.python.org/downloads/windows/) | 运行后台处理程序，安装时将 Python 加入 PATH |
| [FFmpeg 和 FFprobe](https://ffmpeg.org/download.html) | 合并音视频、检查输出、截取原片画面。将两个程序所在的文件夹加入 PATH |
| [Obsidian](https://obsidian.md/download) 与 [DeepSeek API Key](https://platform.deepseek.com/api_keys) | 写入和重新整理笔记时使用。只下载视频可以跳过这两项 |

在解压后的文件夹里打开 PowerShell，确认版本并安装依赖。

```powershell
python --version
ffmpeg -version
ffprobe -version
.\scripts\setup.ps1
.\Shilu.exe
```

如果电脑上装了多个 Python，可使用 `.\scripts\setup.ps1 -Python 'D:\Python312\python.exe'` 指定解释器。只下载视频时可先运行 `.\scripts\setup.ps1 -SkipModel`。如果安全策略拦截脚本，先阅读文件，确认来源及哈希，再根据所在组织的策略处理。

模型默认从 Hugging Face 下载至 `%LOCALAPPDATA%\ShiLuNotes\models\small`。已有兼容的 faster-whisper small 模型时，可在启动前设置 `SHILU_MODEL_DIR` 指向包含 model.bin 的完整模型目录。只复制 model.bin 可能缺少词表等文件。

## 第一篇笔记

1. 打开「连接设置」，选中含有 `.obsidian` 的笔记库根目录。建议先试一个空库。
2. 输入自己的 DeepSeek API Key，点「保存并验证」。看到「已保存，自动使用」后，下次启动无需重输。测试连接只检查能否读取模型列表。生成笔记仍需可用额度。
3. 回到「新建笔记」，粘贴一条完整分享消息。可以保留链接前后的标题、标签和其他文字。
4. 选择「详解」「速览」或「实操」。如需原片截图，保留「保留配图」选项。点「提取笔记」。
5. 完成后点「打开笔记」。视频笔记含来源、摘要、分段时间和可用的原片画面。转写与归纳都可能有误，请复核人名、数字和重要结论。

自动分类使用「游戏」「资源」或「知识」目录。也可以手动指定。配图放在对应目录的 `attachments` 下。文本以 UTF-8 Markdown 保存。程序不自动修改首页和索引。

## 保存视频与批量处理

**只存视频**　粘贴一个或多个链接，点「下载视频」。默认保存到当前用户的 `Downloads\拾录`。两处「更改目录」共用一个设置。本地 MP4 同名时会跳过。这个操作不写入 Obsidian，也不调用 DeepSeek。

**按作者选片**　输入视频、笔记或主页链接，点「作者作品」。多条链接取第一条查作者。也可以先在左栏进入「作者作品」，再粘贴链接并点「提取作品」。搜索、勾选或全选当前搜索结果。之前的勾选在切换筛选后保留，请检查已选数量。

- 「下载选中视频」仅保存视频，混合选择会提示跳过图文。
- 「提取选中笔记」沿用新建笔记页的分类、风格和配图选项。确认后逐条调用模型。
- 「作者主页 / 登录」可用于完成平台要求的登录或验证。关闭平台窗口返回列表，必要时点击「继续加载」。平台可能仅提供部分作品。小红书灰色条目缺少可访问的作品地址，可单独粘贴 App 里的分享链接。

**本地导入**　选取已有音视频后会排队生成笔记。队列仅在本次会话中保留。退出应用会中止剩余任务。

## 平台差异

| 来源 | 输入和处理 |
| --- | --- |
| 抖音 | 公开视频长链接或 v.douyin.com 分享链接 |
| B 站 | BV 号、视频长链接或 b23.tv 短链接。多 P 视频按链接里的 p 参数处理，默认第一集 |
| 小红书 | xhslink.com 短链接、公开笔记页或作者主页。请保留完整分享参数。视频可结合原帖正文，图文按正文整理，最多附五张可读原图。没有图片文字识别功能 |
| 本地文件 | 使用中文语音转写。无音轨或语音过少时可能无法生成摘要 |

## 重新整理

在「重新整理」搜索文件名或目录，选中笔记并选择输出位置与风格。点「整理并另存一版」后，确认是否允许将所选笔记正文发给 DeepSeek。新版本链接到原文件，保留原文和原附件。程序不会再次获取视频。详见[数据说明](../SECURITY.md)。

## 常见问题

| 现象 | 建议 |
| --- | --- |
| 无法启动或验证连接 | 完整解压，检查 Python、依赖、网络和 WebView2。运行安装脚本后重启程序 |
| 密钥已保存，仍无法提取 | 检查是否已选正确的库、密钥权限与余额。网络失败时可点「测试连接」 |
| 提示缺少模型 | 不带 -SkipModel 重跑安装，或检查 SHILU_MODEL_DIR。已有 BiliNote small 缓存也可以复用 |
| 下载失败或只读到部分作品 | 检查是否仍可公开访问，重新分享链接或导入有权使用的本地文件。登录作者页不保证可以下载每条作品 |
| 视频太长或文本超限 | 在线单个媒体文件上限为 420 MiB，提交模型的正文上限为 135,000 字符。将内容分段后重试 |
| 笔记没有截图 | 检查 FFmpeg、配图选项和视频轨。最多选五张，暗场、相似画面或不可读视频会少选或跳过 |
| 任务中止 | 在当前窗口中重试。强制中止时，系统临时文件夹内可能遗留 Shilu- 开头的工作目录 |

更新前退出应用，将新发行包解压到新目录。配置保存在当前用户目录中。卸载时可先在设置中移除密钥，再删除应用目录。如需删除本地模型、配置及平台会话，请先关闭程序并核对 `%LOCALAPPDATA%\ShiLuNotes` 的内容。另存的 MP4 和库内笔记独立保留。
