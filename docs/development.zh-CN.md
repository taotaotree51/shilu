# 构建与开发

[English](development.en.md) · [返回首页](../README.md)

## 从源码运行

在 Windows x64 上准备 [.NET SDK](https://dotnet.microsoft.com/download) 稳定版 8 或更高版本、.NET Framework 4.8、PowerShell、Git 及[运行环境](guide.zh-CN.md#安装)。克隆后从仓库根目录运行。

```powershell
git clone https://github.com/taotaotree51/shilu.git
Set-Location shilu
.\scripts\setup.ps1
.\build.ps1
.\dist\Shilu.exe
```

构建使用已安装 SDK 中版本最高的稳定版 Roslyn 编译器，以及系统 .NET Framework 目录中的 WPF 程序集。脚本先检查 NuGet 缓存，没有对应包时从 NuGet 获取 Microsoft.Web.WebView2 1.0.3595.46，并校验 SHA-256。构建结果写入 dist，包含三个 WebView2 DLL 和两份第三方声明。

| 入口 | 职责 |
| --- | --- |
| `src/App.cs`、`src/Main.xaml` | WPF 窗口、队列、配置、密钥保存和进程通信 |
| `src/Creator.cs` | 作者页、登录窗口、列表筛选、去重与勾选 |
| `src/engine.py` | 平台解析、媒体下载、FFmpeg、转写、DeepSeek 和 Markdown 写入 |
| `scripts/setup.ps1` | 创建独立 Python 环境、安装 requirements.txt、准备模型 |
| `tests/test_engine.py` | 临时库和模拟平台数据的回归测试 |

## 处理流程

窗口为每个任务启动单独的 Python 进程。编译时，XAML、图标与 Python 代码嵌入可执行文件。标准输入先传入指定长度的 UTF-8 代码，再传一行 JSON 任务参数。后台按行输出以制表符分隔的状态。请勿记录原始任务参数，提取任务可能包含 API Key 与本地路径。

提取时先解析来源并检查重复项，然后获取媒体，在 CPU 上进行中文转写。DeepSeek 返回结构化摘要，程序依据时间点抽帧，过滤过暗及相似画面，先保存附件，后在目标目录用临时文件写入新笔记。异常中止时可能遗留附件。重新整理从已有笔记正文开始，创建单独的整理版。

## 环境与测试

默认优先使用 `%LOCALAPPDATA%\ShiLuNotes\runtime\Scripts\python.exe`，找不到时尝试 PATH 中的 python.exe。可用环境变量 `SHILU_PYTHON` 指定 Python 路径，用 `SHILU_MODEL_DIR` 指定模型目录。

```powershell
$runtime = Join-Path $env:LOCALAPPDATA 'ShiLuNotes\runtime\Scripts\python.exe'
& $runtime -m unittest discover -s tests -v
$p = Start-Process .\dist\Shilu.exe -ArgumentList '--selftest' -PassThru -Wait
$p.ExitCode
Get-Content .\dist\selftest.log
```

单元测试使用虚构标识和临时目录。启动自检使用独立设置目录，验证窗口加载及空密钥错误处理。期望退出码为 0，日志以 OK 开头。这两组测试都不调用付费模型，也不能代替真实平台测试。

发布前，用获准使用的样例依次检查手动开始、视频下载、作者列表、批量勾选、临时库写入、重复导入和重新整理。执行 `.\scripts\package.ps1` 会重新构建，按清单生成 ZIP 和 SHA-256 文件。不要上传本机工作目录、个人样例或浏览器会话。
