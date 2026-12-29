<div align="center">

<img src="docs/logo.png" width="88" height="88" alt="Threadvia">

# Threadvia

**拖入一个文件，找回那次 Codex 对话。**  
Drop a file to find the Codex thread behind it.

**简体中文** · [English](README.en.md)

[![Windows x64](https://img.shields.io/badge/Windows-x64-8064cc?style=flat-square)](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)
[![Latest release](https://img.shields.io/github/v/release/jerry765/threadvia?style=flat-square&color=6652a8)](https://github.com/jerry765/threadvia/releases/latest)
[![MIT License](https://img.shields.io/badge/license-MIT-397d71?style=flat-square)](LICENSE)

**[下载 Windows 免安装版](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)** · [快速上手](#快速上手) · [源码构建](#源码构建) · [反馈问题](https://github.com/jerry765/threadvia/issues)

![拖入骑行路线 PDF，核对文件路径，查看当时的要求和回复](docs/demo.gif)

<sub>10 秒演示 · 使用虚构数据 · 界面为简体中文</sub>

</div>

还记得那张骑行路线图，想让 Codex 再标两个补水点，却忘了是在哪次对话里画的？

把 `沿江骑行路线.pdf` 拖进 **Threadvia**，核对路径，点开关联对话。看一眼当时的要求和回复，点 **继续对话**，就能回到 Codex 接着改。

Threadvia 在 Windows 上搜索本机 Codex 记录和关联文件。免安装，无需 API 密钥。

## 快速上手

1. 在当前 Windows 账户下，用 Codex 桌面端完成一次对话。
2. 下载并运行 [Threadvia.exe](https://github.com/jerry765/threadvia/releases/latest/download/Threadvia.exe)。需要 Windows 10/11 x64、.NET Framework 4.8 和 [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。程序未做代码签名。
3. 拖入文件，或按 <kbd>Ctrl</kbd> + <kbd>K</kbd> 搜索一句话。用方向键选择结果，按 <kbd>Enter</kbd> 查看详情。

> [!TIP]
> 关掉窗口后，Threadvia 会留在系统托盘。按 <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>J</kbd> 可以从其他应用直接呼出搜索。若快捷键已被占用，点击托盘图标即可。

## 从你记得的线索开始

| 你手上有什么？ | 可以怎么找？ |
| --- | --- |
| 一份 PDF 或一张图片 | 拖入窗口，打开匹配的文件，查看关联对话。按文件名匹配，重名时记得核对路径。 |
| 一句“标出两处补水点” | 搜索 `补水点`，直接查看命中的提问和回复。换过对话标题也能找到。 |
| 表格里的一行字 | 勾选「同时查文件正文」，在关联的表格、文稿和幻灯片里一起查。 |
| 只记得是上周做的 | 打开「对话时间线」，按日期翻看，或从侧栏进入常用工作区。归档记录也可以查。 |

找到后，可以给对话加星标、改显示名称或固定到工作台，Codex 里的原记录保持不变。

- **换个对话接着做**　打开「续办便笺」，编辑首问、最近补充、上次回复和文件清单，再复制到新对话。
- **把几次的成果一起发**　点文件旁的 `+` 加入「收集箱」，导出新 ZIP。同名文件自动编号，压缩包只包含选中的文件。

<details>
<summary><b>查看工作台完整截图</b></summary>

![Threadvia 工作台、常用工作区、最近对话和文件](docs/preview.png)

</details>

## 常见问题

<details>
<summary><b>为什么没有显示最新记录？</b></summary>

按 <kbd>Ctrl</kbd> + <kbd>R</kbd> 重新读取本机记录。Threadvia 只读访问 `%USERPROFILE%\.codex` 下的 `state_5.sqlite`、`thread_history_1.sqlite` 和 `session_index.jsonl`，当前识别 `source = 'vscode'` 的会话。自定义数据目录或 Codex 内部格式变化可能导致记录不全。「继续对话」依赖 Codex 注册的 `codex://` 协议。

</details>

<details>
<summary><b>拖入文件会上传吗？哪些文件能搜正文？</b></summary>

拖入时只使用文件名。Threadvia 从对话中的本地路径和 `Documents\Codex` 下各会话的 `outputs` 目录关联文件。文件改名后可能匹配不到，被覆盖时打开的是当前版本。

正文搜索默认关闭。启用后会按需读取不超过 24 MiB 的 DOCX、XLSX、PPTX、MD、TXT、CSV 和 TSV，每份约取前 25 万字符。PDF 支持按文件名查找。

</details>

<details>
<summary><b>我的数据保存在哪里？</b></summary>

检索索引保存在进程内存中。全新安装的星标、显示名称、固定项及 WebView2 数据保存在 `%LOCALAPPDATA%\Threadvia`。升级时会沿用已有的本机配置目录。应用不上传对话或文件，不设置开机启动。右键单击托盘图标，选择「退出」即可结束进程。

对话摘录会截短长消息，可能仍含个人信息。分享便笺、文件或问题截图前请先检查，勿上传本机对话库。

</details>

## 源码构建

在 Windows x64 上打开 PowerShell，运行以下命令。

```powershell
git clone https://github.com/jerry765/threadvia.git
cd threadvia
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\dist\Threadvia.exe
```

首次构建从 NuGet 获取 [WebView2 SDK](third-party/README.md)，缓存在 `sdk` 目录。脚本调用 .NET Framework 自带的 C# 编译器，生成单文件程序。

[会话读取](History.cs) · [搜索和打包](Data.cs) · [Windows 集成](Host.cs) · [用户界面](index.html)

## 参与项目

欢迎提交 [Issue](https://github.com/jerry765/threadvia/issues) 或 Pull Request。报告问题时请附 Windows 和 Codex 版本，以及用示例数据复现的步骤。

Threadvia 是独立社区项目，与 OpenAI 无隶属关系。代码采用 [MIT 许可证](LICENSE)，第三方组件保留[各自声明](third-party/README.md)。
