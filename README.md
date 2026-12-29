# MOKE Orbit

**把文件拖进来，找回当时那段 Codex 对话。**

[下载 Windows x64 版](https://github.com/jerry765/moke-orbit/releases/latest/download/MokeOrbit.exe) · [版本记录](https://github.com/jerry765/moke-orbit/releases) · [English](README.en.md) · [MIT](LICENSE)

![工作台用虚构数据展示最近的对话、工作区和关联文件](docs/preview.png)

还记得上次那份骑行路线图，却忘了在哪次对话里做的？把 PDF 拖进 Orbit，点开同名文件，就能看到关联对话、当时的要求和最终回复。点「继续对话」可回到 Codex 接着改。

Orbit 是一款独立开发的 Windows 桌面工具，界面为简体中文。检索在本机完成，无需 API 密钥。上图使用虚构数据。

## 第一次使用

1. 在当前 Windows 账户下用 Codex 桌面端完成一次对话。
2. 从 [Releases](https://github.com/jerry765/moke-orbit/releases/latest) 下载并运行 `MokeOrbit.exe`。程序免安装，发布文件未做代码签名。
3. 按 `Ctrl + K`，输入记得的一句话、项目名或文件名。用 ↑ ↓ 选择，按 Enter 查看详情。

关闭窗口会收进系统托盘。按 `Ctrl + Alt + J` 可随时呼出，按 `Ctrl + R` 更新记录。若快捷键已被占用，可点击托盘图标打开。彻底退出请右键托盘图标，选择「退出」。

## 还可以做什么

| 场景 | 操作 |
| --- | --- |
| 只记得表格里的一段文字 | 搜索时勾选「同时查文件正文」。可检索 DOCX、XLSX、PPTX、TXT、MD、CSV、TSV。 |
| 想换一段新对话继续 | 打开「续办便笺」，编辑之前的要求、最后回复和文件清单，确认后复制。 |
| 几次对话的文件想一起发 | 把需要的文件加入「收集箱」，另存为新的 ZIP。同名文件自动编号，压缩包只含所选文件。 |
| 总要回到同一个项目 | 给对话加星标、改显示名称，或固定到工作台。原始对话保持不变。 |

## 本地数据与限制

- 面向 Windows 10/11 x64，需要 .NET Framework 4.8 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。返回对话使用 Codex 注册的 `codex://` 协议。
- 只读当前用户 `%USERPROFILE%\.codex` 下的 `state_5.sqlite`、`thread_history_1.sqlite` 和 `session_index.jsonl`。当前匹配 `source = 'vscode'` 的本地记录，包含归档对话。Codex 的存储结构可能变化，其他版本或自定义数据目录可能无法显示完整记录。
- 文件来自对话中的本机路径和 `Documents\Codex` 下各会话的 `outputs` 目录。拖入文件时按文件名查找，重名时请核对路径，改名后可能找不到原记录。
- 正文检索按需读取不超过 24 MiB 的受支持文件，每份提取约前 25 万字符。PDF 可按名称查找。长对话展示摘录，敏感行过滤可能遗漏信息，分享便笺或文件前请自行核对。
- 索引在进程内存中构建。星标、固定项、显示名称和 WebView2 数据保存在 `%LOCALAPPDATA%\MokeOrbit`。Orbit 不上传对话或文件，也不设置开机自启。

## 从源码构建

在 Windows x64 上克隆仓库，进入项目根目录后用 PowerShell 运行以下命令。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\dist\MokeOrbit.exe
```

首次构建从 NuGet 获取 [Microsoft.Web.WebView2 1.0.4258.31](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4258.31)，保存在 `sdk` 目录，之后可复用。脚本调用 .NET Framework 自带的 C# 编译器，生成单文件程序。

[History.cs](History.cs) 读取本机记录，[Data.cs](Data.cs) 负责查找、关联和打包，[Host.cs](Host.cs) 管理窗口与系统集成，[index.html](index.html) 包含界面、交互和星球绘制代码。

## 许可与反馈

项目代码采用 [MIT 许可证](LICENSE)。WebView2 SDK 随附的[许可和第三方声明](third-party/WebView2)也内嵌在发布程序中。本项目与 OpenAI 无隶属关系。

[反馈问题](https://github.com/jerry765/moke-orbit/issues)时请说明 Windows 和 Codex 版本、复现步骤。请隐去截图中的私人信息，勿上传本机对话库。
