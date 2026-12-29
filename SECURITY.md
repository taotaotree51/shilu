# 隐私与安全 · Privacy and security

## 中文

**macOS**　验证成功后，密钥保存在系统钥匙串，可在「设置」移除。目录偏好由 UserDefaults 保存。处理环境和模型位于 `~/Library/Application Support/Shilu`，作者页面由 WebKit 管理会话。发布的 DMG 使用临时签名，未经 Apple 公证。安装前请核对来源及 SHA-256。

**数据去向**　视频平台会收到请求及你提交的分享链接。程序在本机处理视频和图片。提取笔记时，DeepSeek 接收标题、语音转写、可用的原帖正文和整理要求。重新整理会发送所选笔记的标题和正文。请先检查文本中的私人信息。单独下载不调用 DeepSeek。

**密钥与会话**　应用将 API Key 用当前 Windows 用户的 DPAPI 加密并保存在 `%LOCALAPPDATA%\ShiLuNotes\secret.bin`。首次输入完整密钥后，保存、切换页面或正常退出都可以触发本地保存。更换密钥时先验证。设置中的移除操作只删除本地副本。若密钥泄露，请立即在 [DeepSeek](https://platform.deepseek.com/api_keys) 撤销并更换。同一 Windows 账户下可运行的其他程序仍可能访问本地数据。

**其他文件**　同目录下的 vault.txt 和 downloads.txt 记录目录。Platforms 存放 WebView2 会话，runtime 和 models 存放运行环境及模型。系统临时目录可能保留中断任务的文件。不要将这些目录提交到仓库或作为问题附件。

**报告问题**　如仓库提供 GitHub 私密漏洞报告入口，请使用该入口。否则请在公开问题中仅请求私下联系，不要发布复现攻击的细节。不要粘贴 API Key、Cookie、个人分享参数、完整日志、私人笔记或包含账号信息的截图。

## English

**macOS.** Verified keys go into Keychain and can be removed in Settings. UserDefaults stores folder preferences. Components and models live under `~/Library/Application Support/Shilu`. WebKit manages creator page sessions. The app in the DMG is ad-hoc signed and has no Apple notarization. Check the source and SHA-256 before installation.

**Data flow.** Video platforms receive network requests and the share links you submit. Media processing happens on your computer. Note extraction sends the title, transcript, available post text and instructions to DeepSeek. Revising a note sends its title and body. Review sensitive text before submitting. Downloads alone do not call DeepSeek.

**Keys and sessions.** The app uses Windows DPAPI for the current user and stores the encrypted key at `%LOCALAPPDATA%\ShiLuNotes\secret.bin`. The first complete key can be saved by the save button, navigating away or closing normally. A replacement is verified before it is stored. Removing a key only deletes the local copy. If exposed, revoke it at [DeepSeek](https://platform.deepseek.com/api_keys) and create a replacement. Other software running as the same Windows user may still access local data.

**Other files.** In the same directory, vault.txt and downloads.txt hold paths, Platforms holds WebView2 sessions, and runtime and models contain dependencies and model files. Interrupted jobs may leave temporary files. Keep these directories out of commits and issue attachments.

**Reporting.** Use GitHub private vulnerability reporting if available. Otherwise, open an issue requesting a private contact channel without publishing exploit details. Do not post keys, cookies, private URL parameters, full logs, notes or account screenshots.
