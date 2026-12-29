# 在 Mac 上安装拾录

[English](macos.en.md) · [返回项目](../README.md) · [下载 Mac 版](https://github.com/taotaotree51/shilu/releases/tag/v1.0.1-macos)

## 安装和首次启动

1. 在 macOS 14 或更高版本的 Mac 上下载 `Shilu-v1.0.1-macOS-universal.dmg` 和同名的 `.sha256` 文件。Apple 芯片与 Intel 共用同一个镜像。
2. 在下载目录打开终端，执行 `shasum -a 256 -c Shilu-v1.0.1-macOS-universal.dmg.sha256`。看到 OK 后打开 DMG，把 Shilu 拖到 Applications，推出镜像，从「应用程序」打开拾录。
3. 这个预览版仅有临时签名，未经 Apple 开发者 ID 签名和公证。若 macOS 提示无法验证开发者，请先核对项目来源与文件校验值。确认可信后，可参照 [Apple 的说明](https://support.apple.com/zh-cn/102445) 在「系统设置 → 隐私与安全性」查看打开选项。若提示文件有害或已损坏，请停止安装。
4. 在「设置」点「安装处理组件」。首次安装从网络获取 Python 3.12、转写和音视频处理依赖。首次转写还会下载 Whisper small 模型。请保持网络畅通，等待安装完成。
5. 要提取笔记，选择包含 `.obsidian` 的库根目录，输入自己的 DeepSeek API Key，点击「验证并保存」。密钥保存在 macOS 钥匙串。仅下载视频时，选择下载目录即可。

## 用法

- 「提取与下载」支持多条分享链接。粘贴后自行选择「下载视频」或「提取笔记」。本地导入可直接选择音视频文件。
- 「作者作品」读取作品或作者链接后，在官方页面翻页或滚动，点「添加本页作品」，筛选并勾选，批量下载或提取。可见数量受登录状态和平台限制，网页登录状态不会转交给独立的下载进程。
- 「重新整理」仅处理库里的 Markdown 文件，确认后会将笔记文字发给 DeepSeek，结果另存。语音识别默认中文，转写和截图在本机完成。请查看[数据去向](../SECURITY.md)。

## 问题处理

- 组件安装失败时，检查可用空间以及 GitHub、PyPI 的连接，回到设置重试。首次转写需要访问 Hugging Face。
- 若平台链接失效，可重新复制公开链接，或导入有权使用的本地文件。处理完成后点「在访达中显示」定位结果。
- 数据目录为 `~/Library/Application Support/Shilu`。卸载前可在设置中移除密钥。删除应用不会自动删除运行环境、模型和用户笔记。

## 从源码构建

在装有 Xcode 和 Python 3 的 Mac 上，按 [GitHub Actions 工作流](../.github/workflows/macos.yml) 的顺序运行各命令。准备脚本校验两个架构的 uv，运行环境脚本安装依赖，测试使用临时库。最后执行 `bash macos/build.sh` 编译 SwiftUI 程序，生成并校验 `build/` 下的 DMG 和 SHA-256。
