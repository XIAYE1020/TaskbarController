# TaskbarController · OLED 任务栏助手

在 Windows x64 上，根据笔记本内屏是否参与桌面来切换任务栏的自动隐藏设置。2.0 新增仅外接屏时保持常亮，并提供跟随系统主题的 Windows 11 风格托盘菜单。

从 [GitHub Releases](https://github.com/XIAYE1020/TaskbarController/releases/latest) 下载 `TaskbarController.exe`。双击运行后，程序会进入自动模式并驻留在右下角托盘，图标可能位于“^”折叠菜单中。无需安装或管理员权限。

| 实际启用的屏幕 | 自动隐藏任务栏 |
| --- | --- |
| 只有笔记本内屏 | 开启 |
| 内屏 + 外接屏（扩展或复制） | 开启 |
| 只有 HDMI / DP 外接屏 | 关闭 |
| 未能可靠识别屏幕类型 | 保留当前状态并提示 |

根据 Windows 报告的活动显示路径判断，而不是仅看是否插着线。“内屏启用”指内屏参与 Windows 桌面；把亮度降到零、屏幕显示黑色或合盖但仍被 Windows 启用，不等于停用内屏。用 Win+P → 仅第二屏幕，可以明确停用内屏。

每 2 秒检查一次，连续两次检测一致后应用，通常在切换显示器后 2–4 秒生效。系统任务栏尚未启动、休眠恢复和插拔过程中的短暂错误会重试。调用 Windows 的正式任务栏 API，无需重启资源管理器。自动隐藏是系统任务栏设置，本工具不对不同屏幕分别设置。

## 手动切换

- 双击托盘图标：切换显示 / 隐藏，同时暂停自动模式。
- 双击本地编译生成的 `Toggle Taskbar.lnk`：同样切换一次；若自动程序未运行，则仅切换一次后退出。
- 左键或右键单击托盘图标打开菜单。点击菜单外的空白处或按 Esc 即可收起，不会切换模式。
- 点击“自动控制任务栏”恢复自动控制。
- 菜单提供“手动自动隐藏”和“手动始终显示”，并显示当前选中的模式。

可把 `Toggle Taskbar.lnk` 复制到桌面，并在快捷方式属性里设置快捷键，例如 Ctrl+Alt+T。仅下载 EXE 时，也可以创建指向该 EXE 并带有 `--toggle` 参数的快捷方式。

## 仅外接屏时保持常亮

在托盘菜单中勾选“仅外接屏时保持常亮”。默认关闭，选择会保存在当前用户的 `HKCU\Software\OledTaskbarController\KeepExternalAwake`，下次启动继续使用。

| 实际启用的屏幕或会话状态 | 勾选常亮后的行为 |
| --- | --- |
| 仅外接屏，桌面已解锁 | 保持屏幕和系统唤醒，并刷新空闲计时以避免普通的超时锁屏 |
| 内屏启用，包括内屏与外接屏同时使用 | 立即释放常亮请求，恢复 Windows 原有的关屏、睡眠和锁屏计时 |
| 显示器切换中、无法识别、锁屏或会话断开 | 暂停常亮，识别稳定且回到已解锁桌面后再判断 |
| 取消勾选或退出助手 | 释放常亮请求 |

常亮与任务栏自动模式独立，手动选择显示或隐藏任务栏时仍会按屏幕状态控制常亮。菜单会显示“屏幕常亮生效中”或当前待机状态。

使用 Windows 的 `SetThreadExecutionState` 请求屏幕和系统持续唤醒，在空闲达到 15 秒时发送零位移的鼠标事件刷新空闲计时。此事件不移动指针或按下按键，某些应用仍可能收到鼠标移动消息。助手每 2 秒检查一次，内屏启用或检测失败时在下一次检查释放请求。恢复 Windows 设置后，空闲时间从最近一次输入继续累计。

手动锁屏、手动睡眠、合盖动作、动态锁及组织强制执行的锁屏策略仍由 Windows 管理。程序不修改 Windows 的超时时间或锁屏策略。管理员窗口、受保护桌面或输入注入限制可能使空闲刷新失败，助手会暂停常亮并提示重试。

## 开机启动和退出

右键托盘图标，勾选“登录 Windows 后自动启动”即可（默认为关闭）。再次点击取消。启动项仅写入当前用户的 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\OledTaskbarController`。启用后请不要移动此文件夹；若需移动，先取消自启，移动后重新勾选。

点击“退出”或运行 `Exit.lnk`，程序退出并保留当前任务栏显示设置，同时释放本进程的屏幕常亮请求。重新启动程序会进入任务栏自动模式，并加载已保存的常亮开关。旧版的 `--exit` 命令也采用此行为。

删除前先取消自启，再从托盘退出，然后删除文件夹即可。

## 源码、验证和命令行

在项目目录中运行以下命令。编译使用 Windows 的 .NET Framework C# 编译器，程序没有外部依赖或联网功能。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\test.ps1
```

默认生成 `TaskbarController.exe` 和三个本机快捷方式 `Start Automatic.lnk`、`Toggle Taskbar.lnk`、`Exit.lnk`，并迁移本目录中旧版自动生成的 `Stop and Restore.lnk`。`Start Automatic.lnk` 可直接启动自动模式。仅生成 EXE 时，在编译命令后加 `-SkipShortcuts`。需要重新生成 `TaskbarController.ico` 时，可在 Windows PowerShell 中运行 `generate-icon.ps1`。编译前先退出正在运行的助手。

`test.ps1` 默认执行 14 个显示策略用例、24 个常亮策略用例、原生结构布局检查和只读诊断。加 `-ExerciseAwake` 可在当前桌面检查常亮激活、空闲刷新和释放，约需 16 秒，实际空闲刷新需要仅外接屏且桌面已解锁。加 `-ExerciseTaskbar` 可验证任务栏切换并恢复测试前状态。

命令支持 `--auto`、`--toggle`、`--hide`、`--show`、`--settings`（打开托盘菜单）、`--exit`。另有只读诊断 `--diagnose [输出文件路径]` 和内置测试 `--self-test [输出文件路径]`。

实现依据：[QueryDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig)、[显示器连接类型](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ne-wingdi-displayconfig_video_output_technology)、[ABM_SETSTATE](https://learn.microsoft.com/en-us/windows/win32/shell/abm-setstate)、[SetThreadExecutionState](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-setthreadexecutionstate)、[SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput)、[窗口圆角](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/ui/apply-rounded-corners)。
