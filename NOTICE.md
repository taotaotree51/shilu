# 项目与依赖声明 · Project and dependency notices

本仓库公开提供项目源码与文档。当前版本未指定额外的开源许可证。若你希望在平台条款和适用法律允许的范围之外复制、修改或分发，请先联系项目维护者。平台名称和商标归各自权利人所有，列出平台名称仅用于说明兼容性。

This repository makes the project source and documentation publicly readable. No additional open-source license has been selected for this release. Contact the maintainer about reuse, modification or redistribution beyond what the applicable law and hosting terms allow. Platform names and marks belong to their owners and identify compatibility.

## 发行包内组件 · Bundled components

Mac 版内含 [uv 0.8.22](https://github.com/astral-sh/uv/tree/0.8.22) 的双架构可执行文件，用于在用户目录安装 Python 和依赖。原始许可文件位于 Shilu.app/Contents/Resources。音视频处理通过单独安装的 [PyAV](https://pyav.org/) 完成。

The Mac app bundles a universal binary of uv 0.8.22 for per-user Python and dependency installation. Its license files are in Shilu.app/Contents/Resources. Media processing uses separately installed PyAV.

Windows 发行包随附 Microsoft.Web.WebView2 1.0.3595.46 的托管程序集、x64 加载器及原始声明。详见压缩包中的 WebView2-LICENSE.txt 和 WebView2-NOTICE.txt。

The Windows package ships the managed assemblies and x64 loader from Microsoft.Web.WebView2 1.0.3595.46. See WebView2-LICENSE.txt and WebView2-NOTICE.txt in that package for the original notices.

## 单独安装或访问 · Installed or accessed separately

- [.NET Framework](https://dotnet.microsoft.com/download/dotnet-framework) · [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
- [Python](https://www.python.org/) · [Requests](https://requests.readthedocs.io/) · [Pillow](https://python-pillow.org/)
- [faster-whisper](https://github.com/SYSTRAN/faster-whisper) · [Whisper small](https://huggingface.co/Systran/faster-whisper-small)
- [FFmpeg / FFprobe](https://ffmpeg.org/) · [Obsidian](https://obsidian.md/) · [DeepSeek](https://platform.deepseek.com/)

各组件、模型及服务适用各自的许可和使用条款。发行包不含模型权重、个人密钥、登录会话或第三方视频。

Separate terms apply to each component, model and service. Model weights, personal credentials, authenticated sessions and third-party videos are excluded from the release.
