<img src="docs/logo.png" width="72" alt="CodexFloat">

# CodexFloat · Codex 中文监控中心

在 Windows 桌面上查看 Codex 正在做什么、上一次活动是什么时候、是否需要你确认。适合把 Codex 留在后台跑任务时使用。**正常完成和主动停止都不会弹出通知。**

**[下载 Windows 免安装版（CodexFloat.exe）](https://github.com/uninhibited58/CodexFloat/releases/latest/download/CodexFloat.exe)** · [版本记录与 SHA-256 校验文件](https://github.com/uninhibited58/CodexFloat/releases/latest) · [反馈问题](https://github.com/uninhibited58/CodexFloat/issues)

## 第一次使用

1. 在 Windows 10 或 11 的 64 位电脑上下载上面的 EXE，放在长期保留的文件夹里。程序依赖 Windows 桌面环境和 .NET Framework 4.8，建议安装系统更新。无需安装 Git、Node.js 或开发工具。
2. 双击 `CodexFloat.exe`。如果看到“等待会话”，请在这台电脑上用 Codex CLI 或支持本地日志的编辑器扩展发起一个任务。
3. 看悬浮窗中的状态、用时和最近活动。双击切换迷你模式，拖动调整位置。点击齿轮打开设置，点击“今日概览”查看各会话。
4. 想开机自动运行，打开“登录时启动”并保存。移动 EXE 后重新保存设置以更新启动路径。

程序未做代码签名。请从上方 GitHub Releases 下载，核对版本及校验值。不要把 GitHub 自动生成的 Source code 压缩包当成安装包。

## 日常使用

![模拟会话生成的今日概览](docs/daily.png)

| 想做什么 | 操作 |
| --- | --- |
| 同时跟踪几个项目 | 打开今日概览，按项目、会话编号末尾和时间区分 |
| 只看某一个会话 | 单击会话行锁定，点击“自动跟随”恢复自动选择 |
| 看最后发生了什么 | 查看所选会话的最近 60 条操作记录 |
| 暂时收起窗口 | 右键隐藏到托盘，单击托盘图标恢复 |
| 彻底关闭 | 右键菜单选择“退出监控” |

工作时长按本机日期计算，多个任务重叠的时间只计算一次。进行中的任务只统计到最近一次活动。工具调用次数按日志里的调用记录统计，不等于执行的命令条数，也不代表计费或 Token 用量。

## 什么时候需要回来看看？

![监控设置](docs/preferences.png)

| 状态 | 含义和建议 |
| --- | --- |
| 处理中、执行命令、应用补丁、检索资料 | 最近收到了相应事件。工具封装可能导致只能显示“调用工具”。 |
| 等待确认 | 收到了明确的请求事件，回到 Codex 查看。部分版本不会在日志中记录授权请求。 |
| 暂无新活动 | 默认 3 分钟没有更新，显示黄色提示。 |
| 长时间无更新 | 默认 10 分钟没有更新，按设置通知。长任务或网络等待也会出现这种情况，不能据此断定卡死。 |
| 已完成、已中断 | 本轮已经结束，静默更新。完成只表示会话结束，不代表所有业务检查都通过。 |
| 任务失败、连接异常、未发现进程 | 回到原窗口查看错误。进程检测只检查本机是否存在名为 codex 的进程，无法判断每个会话的连接状态。 |

阈值可在设置里修改，超时通知时间必须大于黄色提示时间。异常通知和提示音可分别关闭。图中项目和会话为模拟数据。

## 日志与隐私

- 默认读取当前用户的 `%USERPROFILE%\.codex\sessions\` 下的 JSONL 文件。设有 `CODEX_HOME` 时改读该目录下的 `sessions`。启动时扫描历史文件，之后约每两秒检查新增记录。历史日志较大时首次加载可能较慢。
- 解析在本机完成，无需 API Key，不上传日志。监控器读取事件和工具参数用于分类，界面只展示项目名称、会话标识末尾、操作类型和时间。分享截图前请注意遮住敏感项目名。
- 设置在 `%LOCALAPPDATA%\CodexFloat\settings.json`。启动异常时可检查同目录的 `error.txt`。报告问题时请勿直接附带原始会话日志或未脱敏的错误文件。
- 仅支持能在本地生成兼容日志的 Codex 会话。普通 ChatGPT 网页聊天、仅存放在远程服务器或 WSL 内的日志不会自动显示。

## 常见问题

**一直显示等待会话？** 检查当前 Windows 用户的日志目录是否有新写入的 `.jsonl` 文件。更改环境变量后，退出监控器再重新打开。

**双击没有新窗口？** 程序只运行一个实例。检查系统托盘，或退出已经运行的旧版本。

**如何更新或卸载？** 更新时先从托盘退出，再用新 EXE 替换旧文件。卸载前先关闭“登录时启动”并保存，然后退出并删除 EXE。需要清空个人设置时，仅删除上面提到的 CodexFloat 设置目录，请保留 Codex 原始日志。

## 从源码构建

在 64 位 Windows PowerShell 中执行，需要 .NET Framework 4.8、WPF 和框架自带的 C# 编译器。

```powershell
git clone https://github.com/uninhibited58/CodexFloat.git
Set-Location CodexFloat
.\Build.ps1 -Test
.\dist\CodexFloat.exe
```

构建时将 XAML 和多尺寸图标嵌入单个 EXE。测试使用独立模拟数据，结果在 `%LOCALAPPDATA%\CodexFloat\SelfTest`，覆盖通知规则、跨日去重、日志续读、会话锁定、界面加载和设置保存。可用 `Get-FileHash .\dist\CodexFloat.exe -Algorithm SHA256` 核对下载文件，比较时请使用对应版本的校验文件。

| 文件 | 用途 |
| --- | --- |
| `v5/App.cs` | 窗口、托盘、通知、设置和测试入口 |
| `v5/Events.cs` | 会话事件解析、状态判定和时长统计 |
| `v5/Panel.xaml`、`v5/Center.xaml` | 悬浮窗与监控中心界面 |
| `MakeIcon.ps1` | 从矢量路径生成应用图标和 README 标志 |

本项目是独立的第三方工具，与 OpenAI 没有隶属关系。早期监控方案参考了 [Codex Session Watcher](https://github.com/STEVENTAN100/codex-session-watcher)。
